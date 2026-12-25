using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Responsibilities.Events;

internal sealed record ResponsibilityDomainCreated(
    Guid EventId,
    Guid ResponsibilityDomainId,
    Guid FamilyId,
    DateTime OccurredAtUtc) : IDomainEvent;
