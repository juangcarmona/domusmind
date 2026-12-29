using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal sealed class HouseholdListReader(ListsDbContext db) : IHouseholdListReader
{
    public async Task<IReadOnlyList<HouseholdListHeader>> ReadHeadersAsync(Guid familyId,
        IReadOnlyCollection<Guid>? allowedIds, bool shoppingOnly, bool orderByName, int take,
        CancellationToken cancellationToken)
    {
        var lists = Scope(familyId, allowedIds, shoppingOnly);
        var ordered = orderByName ? lists.OrderBy(x => x.Name).ThenBy(x => x.Id) : lists.OrderBy(x => x.Id);
        var headers = await ordered.Take(take).Select(x => new { x.Id, Name = x.Name.Value })
            .ToListAsync(cancellationToken);
        return headers.Select(x => new HouseholdListHeader(x.Id.Value, x.Name)).ToArray();
    }

    public async Task<IReadOnlyList<HouseholdListItemRow>> ReadItemsAsync(Guid familyId,
        IReadOnlyCollection<Guid>? allowedIds, IReadOnlyCollection<Guid> listIds, bool shoppingOnly,
        bool uncheckedOnly, int take, CancellationToken cancellationToken)
    {
        var selected = listIds.Select(ListId.From).ToArray();
        var rows = await Scope(familyId, allowedIds, shoppingOnly).Where(x => selected.Contains(x.Id))
            .SelectMany(l => l.Items, (l, i) => new { l, i })
            .Where(x => !uncheckedOnly || !x.i.Checked)
            .OrderBy(x => x.l.Id).ThenBy(x => x.i.Order).ThenBy(x => x.i.Id).Take(take)
            .Select(x => new { ListId = x.l.Id, ListName = x.l.Name.Value, Name = x.i.Name.Value,
                x.i.Checked, x.i.Quantity, x.i.Order }).ToListAsync(cancellationToken);
        return rows.Select(x => new HouseholdListItemRow(x.ListId.Value, x.ListName, x.Name, x.Checked,
            x.Quantity, x.Order)).ToArray();
    }

    public async Task<IReadOnlyList<HouseholdDatedItem>> ReadDatedItemsAsync(Guid familyId,
        IReadOnlyCollection<Guid>? allowedIds, DateOnly from, DateOnly to, DateTimeOffset fromUtc,
        DateTimeOffset untilUtc, int take, CancellationToken cancellationToken)
    {
        var rows = await Scope(familyId, allowedIds, false).SelectMany(l => l.Items, (l, i) => new { List = l, Item = i })
            .Where(x => !x.Item.Checked && (x.Item.DueDate >= from && x.Item.DueDate <= to
                || x.Item.DueDate == null && x.Item.Reminder >= fromUtc && x.Item.Reminder < untilUtc
                || x.Item.DueDate == null && x.Item.Reminder == null && x.Item.Repeat != null))
            .OrderBy(x => x.List.Id).ThenBy(x => x.Item.Order).ThenBy(x => x.Item.Id).Take(take)
            .Select(x => new { ListId = x.List.Id, ListName = x.List.Name.Value, Name = x.Item.Name.Value,
                x.Item.DueDate, x.Item.Reminder, x.Item.Repeat }).ToListAsync(cancellationToken);
        return rows.Select(x => new HouseholdDatedItem(x.ListId.Value, x.ListName, x.Name, x.DueDate,
            x.Reminder, x.Repeat)).ToArray();
    }

    private IQueryable<SharedList> Scope(Guid familyId, IReadOnlyCollection<Guid>? allowedIds, bool shoppingOnly)
    {
        var lists = db.Set<SharedList>().ForHouseholdGroup(FamilyId.From(familyId)).Where(x => !x.IsArchived);
        if (allowedIds is not null)
        {
            var ids = allowedIds.Select(ListId.From).ToArray();
            lists = lists.Where(x => ids.Contains(x.Id));
        }
        return shoppingOnly ? lists.OfShoppingKind() : lists;
    }
}
