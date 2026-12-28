namespace DomusMind.Modules.MealPlanning.Contracts;

public sealed record RequestShoppingListRequest(
    Guid FamilyId,
    string? ShoppingListName = null);
