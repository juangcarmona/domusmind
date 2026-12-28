using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Responsibilities.Events;

/// <summary>Published when an Area is archived; other modules clear their references to it. It lives in Contracts because Tasks reacts to it.</summary>
public sealed record ResponsibilityDomainArchived(
    Guid EventId,
    Guid ResponsibilityDomainId,
    Guid FamilyId,
    DateTime OccurredAtUtc) : IDomainEvent;
