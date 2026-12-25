using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists;

public sealed class SharedListCatalogReader(IDomusMindDbContext db) : ISharedListCatalogReader
{
    public async Task<IReadOnlyList<SharedListCatalogItem>> ReadVisibleActiveAsync(Guid familyId,
        int limit, CancellationToken cancellationToken) => await db.Set<SharedList>()
        .ForHouseholdGroup(FamilyId.From(familyId)).Where(x => !x.IsArchived)
        .OrderBy(x => x.Id).Take(limit)
        .Select(x => new SharedListCatalogItem(x.Id.Value, x.Name.Value))
        .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> FilterVisibleIdsAsync(Guid familyId,
        IReadOnlyCollection<Guid> candidates, CancellationToken cancellationToken)
    {
        var ids = candidates.Select(ListId.From).ToArray();
        var matching = await db.Set<SharedList>().ForHouseholdGroup(FamilyId.From(familyId))
            .Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
        return matching.Select(x => x.Value).ToArray();
    }
}
