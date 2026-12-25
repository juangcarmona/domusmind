namespace DomusMind.Modules.MealPlanning.Contracts;

public sealed record RequestShoppingListResponse(
    Guid MealPlanId,
    Guid ShoppingListId,
    string ShoppingListName,
    int ItemCount);
