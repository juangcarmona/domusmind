using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Row locks and inserts shared by the scheduler, the runner and the manual run. The trigger row lock serialises every
/// creator of an occurrence for one trigger, across processes; the unique indexes are the last word if a lock were ever missed.
/// </summary>
internal static class TriggerStore
{
    public static Task<WorkTrigger?> LockTriggerAsync(PlatformDbContext db, TriggerId id, CancellationToken cancellationToken) =>
        db.WorkTriggers.FromSqlInterpolated($"SELECT * FROM platform.work_triggers WHERE id = {id.Value} FOR UPDATE").SingleOrDefaultAsync(cancellationToken);

    public static Task<TriggerOccurrence?> LockOccurrenceAsync(PlatformDbContext db, OccurrenceId id, CancellationToken cancellationToken) =>
        db.TriggerOccurrences.FromSqlInterpolated($"SELECT * FROM platform.trigger_occurrences WHERE id = {id.Value} FOR UPDATE").SingleOrDefaultAsync(cancellationToken);

    public static Task<bool> HasActiveAsync(PlatformDbContext db, TriggerId trigger, CancellationToken cancellationToken) =>
        db.TriggerOccurrences.AnyAsync(o => o.TriggerId == trigger && (o.Status == OccurrenceStatuses.Pending || o.Status == OccurrenceStatuses.Running), cancellationToken);

    public static TriggerOccurrence NewOccurrence(
        WorkTrigger trigger, string origin, string key, DateOnly? localDate, DateTimeOffset dueAt, DateTimeOffset now, Guid? requestedBy = null, Guid? retryOf = null) => new()
    {
        Id = OccurrenceId.New(), TriggerId = trigger.Id, HouseholdId = trigger.HouseholdId, Origin = origin, Key = key, LocalDate = localDate,
        DueAt = dueAt, Status = OccurrenceStatuses.Pending, OwnerId = trigger.OwnerId, DefinitionRevision = trigger.DefinitionRevision,
        RequestedBy = requestedBy, RetryOf = retryOf, CreatedAt = now, UpdatedAt = now,
    };

    public static void Close(TriggerOccurrence occurrence, string status, string? result, string? cause, DateTimeOffset now)
    {
        occurrence.Status = status;
        occurrence.Result = result;
        occurrence.Cause = cause;
        occurrence.CompletedAt = now;
        occurrence.UpdatedAt = now;
        occurrence.Revision++;
    }

    public static bool IsUniqueViolation(DbUpdateException exception) => exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
