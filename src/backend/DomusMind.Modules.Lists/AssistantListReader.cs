using DomusMind.Modules.Lists.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal sealed class AssistantListReader(ListsDbContext db) : IAssistantListReader
{
    public async Task<IReadOnlyList<AssistantList>> GetListsAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var lists = await db.Set<SharedList>().AsNoTracking().Include(x => x.Items)
            .Where(x => x.FamilyId == FamilyId.From(familyId) && !x.IsArchived)
            .OrderBy(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
        return lists.Select(x => new AssistantList(x.Id.Value, x.Name.Value,
            x.Items.OrderBy(i => i.Order).ThenBy(i => i.Id).Select(i => new AssistantListItem(
                i.Id.Value, i.Name.Value, i.Quantity, i.Note, i.Checked)).ToArray())).ToArray();
    }

    public async Task<bool> IsActiveTargetAsync(Guid familyId, Guid listId, Guid? itemId,
        CancellationToken cancellationToken)
    {
        var list = await db.Set<SharedList>().AsNoTracking().Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == ListId.From(listId) && x.FamilyId == FamilyId.From(familyId)
                && !x.IsArchived, cancellationToken);
        return list is not null && (itemId is null || list.Items.Any(x => x.Id.Value == itemId));
    }
}
