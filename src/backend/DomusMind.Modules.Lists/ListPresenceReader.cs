using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal sealed class ListPresenceReader(ListsDbContext db, IHouseholdReader household) : IListPresenceReader
{
    public async Task<bool> CanWriteAsync(Guid familyId, Guid listId, Guid account, CancellationToken cancellationToken)
    {
        var viewer = await household.FindMemberByAccountAsync(familyId, account, cancellationToken);
        if (viewer is null || viewer.Role == "Pet") return false;
        return await db.SharedLists.AsNoTracking().AnyAsync(l => l.Id == ListId.From(listId)
            && l.FamilyId == FamilyId.From(familyId)
            && (l.Visibility == ListVisibility.Shared ||
                l.Visibility == ListVisibility.Private && l.CreatedByMemberId == viewer.Id), cancellationToken);
    }

    public async Task<bool> CanReadAllAsync(Guid familyId, Guid[] listIds, Guid account, CancellationToken cancellationToken, bool allowDeleted = false)
    {
        var visible = await household.VisibleListsAsync(db.SharedLists.AsNoTracking(), FamilyId.From(familyId), account, cancellationToken);
        var ids = listIds.Select(ListId.From).ToArray();
        if (!allowDeleted)
            return await visible.CountAsync(l => ids.Contains(l.Id), cancellationToken) == ids.Length;

        // A deleted source may disappear from an already delivered answer. A still private source must remain hidden.
        return !await db.SharedLists.AsNoTracking().AnyAsync(l => ids.Contains(l.Id)
            && !visible.Any(allowed => allowed.Id == l.Id), cancellationToken);
    }
}
