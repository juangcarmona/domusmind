using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

/// <summary>Shopping-list reads and row locks for the Telegram household flows.</summary>
internal sealed class ShoppingLists(DbContextOptions<ListsDbContext> options) : IShoppingLists
{
    public async Task<IReadOnlyList<ShoppingListSummary>> FindAsync(ShoppingListQuery query, ListsSession? session,
        CancellationToken cancellationToken)
    {
        await using var db = Open(session);
        var lists = Candidates(db, query).ForHouseholdGroup(FamilyId.From(query.FamilyId)).OfShoppingKind()
            .Where(x => !x.IsArchived);
        if (query.ExactName is { } exact)
        {
            var name = ListName.Create(exact);
            lists = lists.Where(x => x.Name == name);
        }
        if (query.AllowedListIds is { } allowed)
        {
            var ids = allowed.Select(ListId.From).ToArray();
            lists = lists.Where(x => ids.Contains(x.Id));
        }
        if (query.ListId is { } one)
        {
            var id = ListId.From(one);
            lists = lists.Where(x => x.Id == id);
        }
        var rows = await lists.OrderBy(x => x.Id).Take(query.Take)
            .Select(x => new { x.Id, Name = x.Name.Value, Count = x.Items.Count }).ToListAsync(cancellationToken);
        return rows.Select(x => new ShoppingListSummary(x.Id.Value, x.Name, x.Count)).ToArray();
    }

    public async Task<ShoppingListSnapshot?> GetAsync(Guid familyId, Guid listId, ListsSession? session,
        CancellationToken cancellationToken)
    {
        await using var db = Open(session);
        var id = ListId.From(listId);
        var list = await db.Set<SharedList>().ForHouseholdGroup(FamilyId.From(familyId)).OfShoppingKind()
            .Where(x => !x.IsArchived && x.Id == id).Include(x => x.Items).SingleOrDefaultAsync(cancellationToken);
        return list is null ? null : new ShoppingListSnapshot(list.Id.Value, list.Name.Value,
            list.Items.Select(i => new ShoppingListItemSnapshot(i.Id.Value, i.Name.Value, i.Quantity, i.Note,
                i.Order, i.Checked, i.UpdatedAtUtc, i.UpdatedByMemberId?.Value)).ToArray(), list.Version);
    }

    public async Task<int> CountItemsAsync(Guid familyId, Guid listId, IReadOnlyCollection<Guid> itemIds,
        bool requireChecked, CancellationToken cancellationToken)
    {
        await using var db = Open(null);
        var id = ListId.From(listId);
        var expected = itemIds.Select(ListItemId.From).ToArray();
        return await db.Set<SharedList>().ForHouseholdGroup(FamilyId.From(familyId)).OfShoppingKind()
            .Where(x => !x.IsArchived && x.Id == id).SelectMany(x => x.Items)
            .CountAsync(p => expected.Contains(p.Id) && (!requireChecked || p.Checked), cancellationToken);
    }

    public async Task LockAsync(ListsSession session, Guid listId, IReadOnlyCollection<Guid>? itemIds,
        CancellationToken cancellationToken)
    {
        await using var db = Open(session);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM lists.shared_lists WHERE id = {listId} FOR UPDATE", cancellationToken);
        if (itemIds is { Count: > 0 })
        {
            var ids = itemIds.ToArray();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM lists.shared_list_items WHERE id = ANY({ids}) ORDER BY id FOR UPDATE",
                cancellationToken);
        }
    }

    private static IQueryable<SharedList> Candidates(ListsDbContext db, ShoppingListQuery query) =>
        query.CaseInsensitiveName is { } name
            ? db.Set<SharedList>().FromSqlInterpolated(
                $"SELECT * FROM lists.shared_lists WHERE lower(name) = lower({name.Trim()})")
            : db.Set<SharedList>();

    private ListsDbContext Open(ListsSession? session)
    {
        if (session is null) return new ListsDbContext(options);
        var builder = new DbContextOptionsBuilder<ListsDbContext>();
        builder.UseNpgsql(session.Connection);
        var db = new ListsDbContext(builder.Options);
        if (session.Transaction is { } transaction)
            db.Database.UseTransaction(transaction);
        return db;
    }
}
