using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Lists.Events;

internal sealed record ListAreaCleared(
    Guid EventId,
    Guid ListId,
    Guid FamilyId,
    Guid PreviousAreaId,
    DateTime OccurredAtUtc) : IDomainEvent;
