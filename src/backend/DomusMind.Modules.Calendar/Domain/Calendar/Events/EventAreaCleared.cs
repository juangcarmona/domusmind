using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Calendar.Events;

internal sealed record EventAreaCleared(
    Guid EventId,
    Guid CalendarEventId,
    Guid FamilyId,
    Guid PreviousAreaId,
    DateTime OccurredAtUtc) : IDomainEvent;
