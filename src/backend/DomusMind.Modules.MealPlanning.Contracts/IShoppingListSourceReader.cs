namespace DomusMind.Modules.MealPlanning.Contracts;

/// <summary>Derives the ingredients of a meal plan's recipe slots, for the shopping-list reaction in Lists.</summary>
public interface IShoppingListSourceReader
{
    Task<IReadOnlyList<ShoppingListIngredient>> GetIngredientsAsync(Guid mealPlanId, Guid familyId,
        CancellationToken cancellationToken);
}

public sealed record ShoppingListIngredient(string Name, string? Unit, decimal? Quantity);
