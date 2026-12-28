using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.MealPlanning.Events;

internal sealed record WeeklyTemplateApplied(
    Guid Id,
    Guid TemplateId,
    Guid MealPlanId,
    DateTime OccurredAtUtc
) : IDomainEvent;
