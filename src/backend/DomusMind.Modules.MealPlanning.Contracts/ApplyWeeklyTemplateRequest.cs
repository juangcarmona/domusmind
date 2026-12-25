namespace DomusMind.Modules.MealPlanning.Contracts;

public sealed record ApplyWeeklyTemplateRequest(
    Guid MealPlanId,
    Guid FamilyId,
    DateOnly WeekStart,
    Guid TemplateId);
