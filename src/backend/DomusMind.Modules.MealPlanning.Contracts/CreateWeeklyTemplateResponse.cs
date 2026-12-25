namespace DomusMind.Modules.MealPlanning.Contracts;

public sealed record CreateWeeklyTemplateResponse(
    Guid TemplateId,
    Guid FamilyId,
    string Name,
    int SlotCount);
