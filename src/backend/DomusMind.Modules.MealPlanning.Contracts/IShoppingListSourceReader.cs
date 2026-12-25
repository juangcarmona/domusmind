namespace DomusMind.Modules.MealPlanning.Contracts;

public interface IShoppingListSourceReader
{
    Task<IReadOnlyList<ShoppingListIngredient>> GetIngredientsAsync(Guid mealPlanId, Guid familyId,
        CancellationToken cancellationToken);
}

public sealed record ShoppingListIngredient(string Name, string? Unit, decimal? Quantity);
