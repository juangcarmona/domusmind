using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.MealPlanning.Events;

internal sealed record MealPlanCopiedFromPreviousWeek(
    Guid Id,
    Guid SourceMealPlanId,
    Guid TargetMealPlanId,
    DateTime OccurredAtUtc
) : IDomainEvent;
