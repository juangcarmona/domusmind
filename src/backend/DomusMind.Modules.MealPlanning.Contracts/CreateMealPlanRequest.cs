namespace DomusMind.Modules.MealPlanning.Contracts;

public sealed record CreateMealPlanRequest(
    Guid MealPlanId,
    Guid FamilyId,
    DateOnly WeekStart,
    Guid? ResponsibilityDomainId = null);
