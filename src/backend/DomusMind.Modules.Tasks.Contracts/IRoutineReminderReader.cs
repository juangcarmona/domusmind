namespace DomusMind.Modules.Tasks.Contracts;

public sealed record RoutineReminderOccurrence(Guid RoutineId, string Name, DateTime StartsAt, bool HasTime,
    DateTime SentAt, bool AtItsOwnTime, IReadOnlyCollection<Guid> TargetMemberIds, DateOnly OriginalDate);

public interface IRoutineReminderReader
{
    Task<IReadOnlyList<RoutineReminderOccurrence>> GetDueAsync(Guid familyId, DateTime after, DateTime until, CancellationToken ct);
    Task<IReadOnlySet<(Guid RoutineId, DateOnly Original)>> FutureMovesAsync(Guid familyId, DateOnly today, CancellationToken ct);
    Task<RoutineReminderOccurrence?> FindAsync(Guid familyId, Guid routineId, DateOnly date, CancellationToken ct);
}
