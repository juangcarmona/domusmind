using System.Text;

namespace DomusMind.Modules.Lists.Contracts;

public interface IShoppingWriteSession
{
    Task JoinAsync(ListsSession session, Guid family, Guid user, CancellationToken ct);
}

public sealed record ShoppingProduct(string Name, string? Quantity, string? Note);

public static class ShoppingChanges
{
    public static bool ValidProducts(IReadOnlyList<ShoppingProduct> items) =>
        items.Count is >= 1 and <= 5 && !items.Any(item => item is null
            || !BoundedText(item.Name, 160)
            || item.Quantity is not null && !BoundedText(item.Quantity, 100)
            || item.Note is not null && !BoundedText(item.Note, 500))
        && items.Select(item => item.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == items.Count;

    public static bool BoundedText(string? value, int bytes) => !string.IsNullOrWhiteSpace(value)
        && Encoding.UTF8.GetByteCount(value) <= bytes && !value.Any(char.IsControl);

    public static async Task<Guid[]> AddAsync(IListWriter writer, Guid family, Guid list, Guid member, Guid user,
        IEnumerable<ShoppingProduct> products, CancellationToken ct)
    {
        var ids = new List<Guid>();
        foreach (var product in products)
        {
            var added = await writer.AddItemAsync(list, product.Name, product.Quantity, product.Note, member, user, family, ct);
            ids.Add(added.ItemId);
        }
        return [.. ids];
    }

    public static ShoppingListItemSnapshot? Changed(IEnumerable<ShoppingListItemSnapshot> items, Guid[] ids, DateTime[] versions) =>
        items.FirstOrDefault(item => item.ChangedAtUtc != versions[Array.IndexOf(ids, item.Id)]);

    public static async Task RemoveAddedAsync(IListWriter writer, Guid list, IEnumerable<ShoppingListItemSnapshot> items,
        Guid user, CancellationToken ct)
    {
        foreach (var item in items)
            await writer.RemoveItemAsync(list, item.Id, user, ct);
    }
}
