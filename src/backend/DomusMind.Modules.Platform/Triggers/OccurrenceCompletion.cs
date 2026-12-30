using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Reads the queue item of each running occurrence. A completed run keeps its answer as a draft only if the grants still stand
/// (revocation applies before an unfinished result is shown); a failed, expired or cancelled one did not run, with the queue's code
/// as its cause. A scheduled or retried summary moves the summarised version; a manual run does not.
/// </summary>
internal sealed class OccurrenceCompletion(PlatformDbContext db, WorkQueue queue, TimeProvider clock, IOptions<TriggerOptions> options, AgendaAssignmentRuns assignments)
{
    public async Task CompleteRunningAsync(CancellationToken cancellationToken)
    {
        var ids = await db.TriggerOccurrences.AsNoTracking().Where(o => o.Status == OccurrenceStatuses.Running).Select(o => o.Id).ToListAsync(cancellationToken);
        foreach (var id in ids) await CompleteAsync(id, cancellationToken);
    }

    /// <summary>A publication claimed long ago with no outcome may have been sent: it becomes uncertain, is checked before any send and is never simply repeated.</summary>
    public async Task SettleStaleClaimsAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var cutoff = now - options.Value.ClaimTimeout;
        await db.TriggerOccurrences.Where(o => o.Delivery == OccurrenceDeliveries.Claimed && o.UpdatedAt < cutoff)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Delivery, OccurrenceDeliveries.Uncertain)
                .SetProperty(o => o.DeliveryCause, "claim_without_outcome").SetProperty(o => o.UpdatedAt, now)
                .SetProperty(o => o.Revision, o => o.Revision + 1), cancellationToken);
    }

    private async Task CompleteAsync(OccurrenceId id, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var occurrence = await TriggerStore.LockOccurrenceAsync(db, id, cancellationToken);
        if (occurrence is not { Status: OccurrenceStatuses.Running, WorkItemId: { } workItem }) return;
        var now = clock.GetUtcNow();
        var trigger = await db.WorkTriggers.SingleAsync(t => t.Id == occurrence.TriggerId, cancellationToken);
        var recurringAgenda = trigger.Job == TriggerJobs.RecurringAgenda;
        if (recurringAgenda && await assignments.StopIfUnauthorizedAsync(trigger, occurrence, now, cancellationToken))
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var item = await queue.GetAsync(new WorkItemId(workItem), cancellationToken);
        if (item?.Status is WorkStatus.Queued or WorkStatus.Claimed) return;
        if (recurringAgenda)
            AgendaAssignmentRuns.Complete(occurrence, item, now);
        else switch (item?.Status)
        {
            case WorkStatus.Completed:
                await StoreAnswerAsync(occurrence, AgentRequestPayload.AnswerOf(item.Outcome), now, cancellationToken);
                break;
            default:
                TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, item?.OutcomeCode ?? item?.Status ?? "agents_unavailable", now);
                break;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task StoreAnswerAsync(TriggerOccurrence occurrence, string? answer, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!await queue.IsFamilyAgentAdmittedAsync(occurrence.HouseholdId, TriggerRunPayload.Agent, cancellationToken))
        {
            TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, OccurrenceCauses.AgentStopped, now);
            return;
        }

        var trigger = await db.WorkTriggers.AsNoTracking().SingleAsync(t => t.Id == occurrence.TriggerId, cancellationToken);
        if (trigger.IsRemoved || !trigger.ExecutionGranted || !trigger.SourceGranted)
        {
            TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.NotAllowed, OccurrenceCauses.GrantRevoked, now);
            return;
        }

        occurrence.Draft = answer;
        TriggerStore.Close(occurrence, OccurrenceStatuses.Completed, OccurrenceResults.Summarised, null, now);
        if (occurrence.Origin == OccurrenceOrigins.Manual) return;
        var version = occurrence.SourceVersion;
        await db.WorkTriggers.Where(t => t.Id == occurrence.TriggerId).ExecuteUpdateAsync(s => s.SetProperty(t => t.SummarisedVersion, version), cancellationToken);
    }
}
