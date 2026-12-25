using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists;

public sealed class ListProposalReader(IDomusMindDbContext db) : IListProposalReader
{
    public async Task<ListProposalSnapshot?> FindAsync(Guid familyId, Guid listId,
        bool includeArchived, CancellationToken cancellationToken)
    {
        var list = await db.Set<SharedList>().AsNoTracking().Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == ListId.From(listId) && x.FamilyId == FamilyId.From(familyId)
                && (includeArchived || !x.IsArchived), cancellationToken);
        return list is null ? null : new ListProposalSnapshot(list.Items.Select(x =>
            new ListProposalItem(x.Id.Value, x.Name.Value, x.Quantity, x.Note)).ToArray());
    }
}
