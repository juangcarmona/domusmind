using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.MealPlanning;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Meal Planning reads the item count of a derived shopping list from the core lists until Lists moves.</summary>
public sealed class ShoppingListItemCounter(DomusMindDbContext db) : IShoppingListItemCounter
{
    public Task<int> CountItemsAsync(Guid shoppingListId, CancellationToken cancellationToken)
    {
        var id = ListId.From(shoppingListId);
        return db.Set<SharedList>().AsNoTracking().Where(list => list.Id == id)
            .Select(list => list.Items.Count).SingleAsync(cancellationToken);
    }
}
