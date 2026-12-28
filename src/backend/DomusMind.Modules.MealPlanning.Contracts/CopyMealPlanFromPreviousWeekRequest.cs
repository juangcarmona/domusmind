namespace DomusMind.Modules.MealPlanning.Contracts;

public sealed record CopyMealPlanFromPreviousWeekRequest(
    Guid MealPlanId,
    Guid FamilyId,
    DateOnly WeekStart,
    Guid? SourceMealPlanId = null);
