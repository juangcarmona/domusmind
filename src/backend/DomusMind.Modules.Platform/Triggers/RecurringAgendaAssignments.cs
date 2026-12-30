using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Triggers;

internal sealed record AgendaAssignmentDefinition(string Prompt, string Scope);

internal sealed class RecurringAgendaAssignments(PlatformDbContext db, WorkQueue queue, TimeProvider clock)
    : IRecurringAgendaAssignments
{
    internal static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<RecurringAssignmentSlot>?> ProposeAsync(AgendaAssignmentOffer offer, AgendaAssignmentScope scope, CancellationToken ct)
    {
        if (scope.PairingId != offer.Pairing || offer.Prompt is not { Length: > 0 and <= 1800 }
            || string.IsNullOrWhiteSpace(offer.Prompt) || !TriggerTiming.TryZone(offer.TimeZone, out var zone)
            || PreviewRecurringAssignment.Times(offer.Schedule) is not { } week)
            return null;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await queue.LockFamilyAdmissionAsync(offer.Household, ct);
        if (!await queue.IsFamilyAgentAdmittedAsync(offer.Household, TriggerRunPayload.Agent, ct)) return null;
        var id = new TriggerId(offer.Origin);
        if (await db.WorkTriggers.AnyAsync(trigger => trigger.Id == id, ct)) return null;
        var now = clock.GetUtcNow();
        db.WorkTriggers.Add(new WorkTrigger
        {
            Id = id, Job = TriggerJobs.RecurringAgenda, SourceModule = TriggerJobs.AgendaSource,
            SourceRecordId = scope.PairingId.ToString("D"), HouseholdId = offer.Household,
            OwnerId = offer.Requester, CreatedBy = offer.Requester, CreatedAt = now, UpdatedAt = now,
            TimeZoneId = offer.TimeZone, WeeklyAtLocal = week,
            Assignment = JsonSerializer.Serialize(new AgendaAssignmentDefinition(offer.Prompt, scope.Version), Wire),
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return TriggerTiming.Next(default, zone, now, 3, week)
            .Select(slot => new RecurringAssignmentSlot(slot.LocalDate, slot.Skipped is null ? slot.DueAt : null, slot.Skipped)).ToArray();
    }

    public async Task<bool> ConfirmAsync(Guid origin, Guid household, Guid requester, AgendaAssignmentScope scope, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await queue.LockFamilyAdmissionAsync(household, ct);
        var trigger = await TriggerStore.LockTriggerAsync(db, new TriggerId(origin), ct);
        var now = clock.GetUtcNow();
        if (trigger is not { Job: TriggerJobs.RecurringAgenda, State: TriggerStates.Disabled }
            || trigger.HouseholdId != household || trigger.OwnerId != requester
            || trigger.SourceRecordId != scope.PairingId.ToString("D") || trigger.CreatedAt.AddMinutes(15) <= now
            || Definition(trigger)?.Scope != scope.Version
            || !await queue.IsFamilyAgentAdmittedAsync(household, TriggerRunPayload.Agent, ct)) return false;

        trigger.SetGrants(true, true, true, now);
        trigger.Enable(now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    internal static AgendaAssignmentDefinition? Definition(WorkTrigger trigger) =>
        trigger.Assignment is { } stored ? JsonSerializer.Deserialize<AgendaAssignmentDefinition>(stored, Wire) : null;
}
