using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Tasks.Events;

public sealed record RoutineDayMoved(Guid EventId, Guid RoutineId, DateOnly OriginalDate, DateOnly? ReplacementDate,
    TimeOnly? Time, TimeOnly? EndTime, DateTime OccurredAtUtc) : IDomainEvent;
