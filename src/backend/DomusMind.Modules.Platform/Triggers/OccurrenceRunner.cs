using System.Text.Json.Nodes;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Runs one pending occurrence under the grants and state current now (BR-AGENT-WORK-IS-GRANTED). It checks the trigger, its
/// owner and the three grants, reads the source, checks again, and then either records the result or queues one agent run in
/// the same transaction. "Nothing new", "source unavailable" and "not allowed" are different results and call no model.
/// </summary>
internal sealed class OccurrenceRunner(
    PlatformDbContext db, WorkQueue queue, IEnumerable<IJobSource> sources, IUserFamilyAccessReader households,
    TimeProvider clock, IOptions<TriggerOptions> options, AgendaAssignmentRuns assignments)
{
    public async Task RunPendingAsync(CancellationToken cancellationToken)
    {
        var ids = await db.TriggerOccurrences.AsNoTracking().Where(o => o.Status == OccurrenceStatuses.Pending)
            .OrderBy(o => o.CreatedAt).Select(o => o.Id).ToListAsync(cancellationToken);
        foreach (var id in ids) await RunAsync(id, cancellationToken);
    }

    public async Task RunAsync(OccurrenceId id, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var occurrence = await TriggerStore.LockOccurrenceAsync(db, id, cancellationToken);
        if (occurrence is not { Status: OccurrenceStatuses.Pending }) return;
        var trigger = await db.WorkTriggers.SingleAsync(t => t.Id == occurrence.TriggerId, cancellationToken);
        var now = clock.GetUtcNow();

        if (trigger.Job == TriggerJobs.RecurringAgenda)
            await assignments.StartAsync(trigger, occurrence, now, cancellationToken);
        else if (Stopped(trigger, occurrence) is { } stop)
        {
            TriggerStore.Close(occurrence, OccurrenceStatuses.Skipped, null, stop, now);
        }
        else if (occurrence.Origin == OccurrenceOrigins.Scheduled && now > occurrence.DueAt + options.Value.StartWindow)
        {
            // Left pending by a stop or a failing pass: it is never run late.
            TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, OccurrenceCauses.StartWindowPassed, now);
        }
        else if (!await queue.IsFamilyAgentAdmittedAsync(occurrence.HouseholdId, TriggerRunPayload.Agent, cancellationToken))
        {
            TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, OccurrenceCauses.AgentStopped, now);
        }
        else if (await Refusal(trigger, occurrence, cancellationToken) is { } refusal)
        {
            TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.NotAllowed, refusal, now);
        }
        else
        {
            var reading = await ReadSourceAsync(trigger, occurrence, cancellationToken);
            await db.Entry(trigger).ReloadAsync(cancellationToken);
            if (Stopped(trigger, occurrence) is { } stoppedLater)
                TriggerStore.Close(occurrence, OccurrenceStatuses.Skipped, null, stoppedLater, now);
            else if (await Refusal(trigger, occurrence, cancellationToken) is { } revoked)
                TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.NotAllowed, revoked, now);
            else
                await DecideAsync(trigger, occurrence, reading, now, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>A trigger that was paused, disabled, changed or removed starts nothing; a manual run or retry only needs it not removed.</summary>
    private static string? Stopped(WorkTrigger trigger, TriggerOccurrence occurrence)
    {
        if (trigger.IsRemoved) return OccurrenceCauses.NotEnabled;
        if (occurrence.Origin != OccurrenceOrigins.Scheduled) return null;
        if (trigger.DefinitionRevision != occurrence.DefinitionRevision) return OccurrenceCauses.TriggerChanged;
        return trigger.State == TriggerStates.Enabled ? null : OccurrenceCauses.NotEnabled;
    }

    private async Task<string?> Refusal(WorkTrigger trigger, TriggerOccurrence occurrence, CancellationToken cancellationToken)
    {
        occurrence.SourceGranted = trigger.SourceGranted;
        occurrence.ExecutionGranted = trigger.ExecutionGranted;
        occurrence.PublicationGranted = trigger.PublicationGranted;
        if (await households.GetFamilyIdForUserAsync(trigger.OwnerId, cancellationToken) != trigger.HouseholdId) return OccurrenceCauses.OwnerNotInHousehold;
        if (!trigger.ExecutionGranted) return OccurrenceCauses.ExecutionNotGranted;
        return trigger.SourceGranted ? null : OccurrenceCauses.SourceNotGranted;
    }

    private async Task<JobSourceReading> ReadSourceAsync(WorkTrigger trigger, TriggerOccurrence occurrence, CancellationToken cancellationToken)
    {
        var source = sources.FirstOrDefault(s => s.Module == trigger.SourceModule);
        if (source is null) return JobSourceReading.Unavailable;
        try
        {
            return await source.ReadAsync(occurrence.HouseholdId, trigger.SourceRecordId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return JobSourceReading.Unavailable;
        }
    }

    private async Task DecideAsync(WorkTrigger trigger, TriggerOccurrence occurrence, JobSourceReading reading, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (reading.Status == JobSourceStatus.NotAllowed)
            TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.NotAllowed, null, now);
        else if (reading.Status != JobSourceStatus.Available || reading.Version is null)
            TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.SourceUnavailable, null, now);
        else if (reading.Version == trigger.SummarisedVersion || string.IsNullOrWhiteSpace(reading.Content))
        {
            occurrence.SourceVersion = reading.Version;
            TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.NothingNew, null, now);
        }
        else
        {
            var settings = options.Value;
            var item = await queue.EnqueueFamilyRequestAsync(occurrence.HouseholdId,
                new EnqueueRequest(
                    TriggerRunPayload.Kind, TriggerRunPayload.Agent, TriggerRunPayload.Create(occurrence.Id.Value, reading.Content ?? string.Empty),
                    $"trigger-occurrence:{occurrence.Id.Value:N}", now + settings.RunDeadline, settings.RunMaxAttempts,
                    Routing: WorkRoutings.LocalOnly),
                cancellationToken);
            if (item is not { } admitted)
            {
                TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, OccurrenceCauses.AgentStopped, now);
                return;
            }

            occurrence.Status = OccurrenceStatuses.Running;
            occurrence.WorkItemId = admitted.Value;
            occurrence.SourceVersion = reading.Version;
            occurrence.UpdatedAt = now;
            occurrence.Revision++;
        }
    }
}

/// <summary>The JSON of a "trigger-run" work item. It carries the instruction and the source text the core read; the agents host receives only the text.</summary>
internal static class TriggerRunPayload
{
    public const string Kind = "trigger-run";
    public const string Agent = "owl";

    /// <summary>How the agent that ran the job signs what it wrote.</summary>
    public const string AgentName = "Owl";

    public static string Create(Guid occurrence, string content) =>
        new JsonObject
        {
            ["text"] = "Write a short, plain summary for the household of what is in the following source, which changed since the last summary. "
                       + "Use only the text below. Do not guess. If nothing needs attention, say so in one sentence.\n\n" + content,
            ["occurrence"] = occurrence.ToString("D"),
        }.ToJsonString();
}
