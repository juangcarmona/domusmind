using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists;

public sealed class ListItemCountReader(IDomusMindDbContext db) : IListItemCountReader
{
    public Task<int> CountAsync(Guid listId, CancellationToken cancellationToken) =>
        db.Set<SharedList>().AsNoTracking()
            .Where(list => list.Id == ListId.From(listId))
            .Select(list => list.Items.Count)
            .SingleAsync(cancellationToken);
}
