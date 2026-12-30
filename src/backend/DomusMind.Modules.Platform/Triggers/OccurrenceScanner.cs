using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Turns due local slots into occurrences. For each enabled trigger it takes the row lock, finds the latest due slot after the
/// date fence and the enable time, and in the same transaction inserts the occurrence and moves the fence. A slot that passed
/// its start window, or that meets a running occurrence, is recorded as not run; it is never run late (BR-TRIGGER-IS-NOT-PUBLICATION).
/// </summary>
internal sealed class OccurrenceScanner(PlatformDbContext db, TimeProvider clock, IOptions<TriggerOptions> options)
{
    public async Task ScanAsync(CancellationToken cancellationToken)
    {
        var ids = await db.WorkTriggers.AsNoTracking().Where(t => t.State == TriggerStates.Enabled).Select(t => t.Id).ToListAsync(cancellationToken);
        foreach (var id in ids) await ScanOneAsync(id, cancellationToken);
    }

    private async Task ScanOneAsync(TriggerId id, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var trigger = await TriggerStore.LockTriggerAsync(db, id, cancellationToken);
        var now = clock.GetUtcNow();
        if (trigger is not { State: TriggerStates.Enabled } || !TriggerTiming.TryZone(trigger.TimeZoneId, out var zone)) return;
        if (TriggerTiming.LatestDue(trigger.AtLocal, zone, now, trigger.LocalDateFence, trigger.EnabledAt, trigger.WeeklyAtLocal) is not { } slot) return;

        var occurrence = TriggerStore.NewOccurrence(trigger, OccurrenceOrigins.Scheduled, slot.Key, slot.LocalDate, slot.DueAt, now);
        if (slot.Skipped is { } skipped)
            TriggerStore.Close(occurrence, OccurrenceStatuses.Skipped, null, skipped, now);
        else if (now > slot.DueAt + options.Value.StartWindow)
            TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, OccurrenceCauses.StartWindowPassed, now);
        else if (await TriggerStore.HasActiveAsync(db, trigger.Id, cancellationToken))
            TriggerStore.Close(occurrence, OccurrenceStatuses.DidNotRun, null, OccurrenceCauses.Overlap, now);

        var date = slot.LocalDate;
        db.TriggerOccurrences.Add(occurrence);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (TriggerStore.IsUniqueViolation(exception))
        {
            // Another process already recorded this slot; the failed statement aborted the transaction, so only the fence is set.
            db.ChangeTracker.Clear();
            await transaction.RollbackAsync(cancellationToken);
            await db.WorkTriggers.Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.LocalDateFence, date), cancellationToken);
            return;
        }

        await db.WorkTriggers.Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.LocalDateFence, date), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
