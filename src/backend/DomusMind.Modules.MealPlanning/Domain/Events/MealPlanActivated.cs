using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.MealPlanning.Events;

internal sealed record MealPlanActivated(
    Guid EventId,
    Guid MealPlanId,
    Guid FamilyId,
    DateTime OccurredAtUtc) : IDomainEvent;
