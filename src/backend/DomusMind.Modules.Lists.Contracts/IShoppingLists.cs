using System.Data.Common;

namespace DomusMind.Modules.Lists.Contracts;

/// <summary>A caller's open database connection and transaction, so Lists reads and locks join the caller's unit of work.</summary>
public sealed record ListsSession(DbConnection Connection, DbTransaction? Transaction);

public sealed record ShoppingListQuery(Guid FamilyId, string? ExactName = null, string? CaseInsensitiveName = null,
    IReadOnlyCollection<Guid>? AllowedListIds = null, Guid? ListId = null, int Take = int.MaxValue);

public sealed record ShoppingListSummary(Guid Id, string Name, int ItemCount);

public sealed record ShoppingListItemSnapshot(Guid Id, string Name, string? Quantity, string? Note, int Order,
    bool Checked, DateTime ChangedAtUtc, Guid? ChangedByMemberId);

/// <summary>The version changes with every change of the list or of its items.</summary>
public sealed record ShoppingListSnapshot(Guid Id, string Name, IReadOnlyList<ShoppingListItemSnapshot> Items, long Version);

/// <summary>Reads and row locks over the active shared shopping lists of a household group.</summary>
public interface IShoppingLists
{
    /// <summary>Returns active shared shopping lists ordered by id.</summary>
    Task<IReadOnlyList<ShoppingListSummary>> FindAsync(ShoppingListQuery query, ListsSession? session,
        CancellationToken cancellationToken);

    Task<ShoppingListSnapshot?> GetAsync(Guid familyId, Guid listId, ListsSession? session,
        CancellationToken cancellationToken);

    /// <summary>Counts the listed items that exist in the list and, when requested, are checked.</summary>
    Task<int> CountItemsAsync(Guid familyId, Guid listId, IReadOnlyCollection<Guid> itemIds, bool requireChecked,
        CancellationToken cancellationToken);

    /// <summary>Locks the list row, then the item rows in id order, inside the caller's transaction.</summary>
    Task LockAsync(ListsSession session, Guid listId, IReadOnlyCollection<Guid>? itemIds,
        CancellationToken cancellationToken);
}
