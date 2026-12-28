using DomusMind.Modules.Lists.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal sealed class ListPresenceReader(ListsDbContext db) : IListPresenceReader
{
    public Task<bool> ExistsInFamilyAsync(Guid familyId, Guid listId, CancellationToken cancellationToken) =>
        db.Set<SharedList>().AsNoTracking().AnyAsync(x => x.Id == ListId.From(listId)
            && x.FamilyId == FamilyId.From(familyId), cancellationToken);
}
