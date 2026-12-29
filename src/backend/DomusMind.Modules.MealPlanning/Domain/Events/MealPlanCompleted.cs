using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.MealPlanning.Events;

internal sealed record MealPlanCompleted(
    Guid EventId,
    Guid MealPlanId,
    Guid FamilyId,
    DateTime OccurredAtUtc) : IDomainEvent;
