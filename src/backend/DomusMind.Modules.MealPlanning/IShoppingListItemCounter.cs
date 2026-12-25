namespace DomusMind.Modules.MealPlanning;

/// <summary>Reads how many items a derived shopping list holds. Implemented by the host until Lists exposes a port.</summary>
public interface IShoppingListItemCounter
{
    Task<int> CountItemsAsync(Guid shoppingListId, CancellationToken cancellationToken);
}
