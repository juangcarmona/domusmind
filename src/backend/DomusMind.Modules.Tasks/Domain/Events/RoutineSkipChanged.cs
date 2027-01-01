using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Tasks.Events;

public sealed record RoutineSkipChanged(
    Guid EventId,
    Guid RoutineId,
    DateOnly Date,
    bool Skipped,
    DateTime OccurredAtUtc) : IDomainEvent;
