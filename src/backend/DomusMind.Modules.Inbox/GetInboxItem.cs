using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Inbox;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox;

internal static class GetInboxItem
{
    internal sealed record Query(Guid InboxItemId, Guid UserId) : IQuery<InboxItemModel?>;

    internal sealed class Handler(InboxDbContext db, IFamilyAuthorizationService auth)
        : IQueryHandler<Query, InboxItemModel?>
    {
        public async Task<InboxItemModel?> Handle(Query query, CancellationToken ct)
        {
            var item = await db.Set<InboxItem>().AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == InboxItemId.From(query.InboxItemId), ct);
            if (item is null) return null;
            if (!await auth.CanAccessFamilyAsync(query.UserId, item.FamilyId.Value, ct))
                throw new UnauthorizedAccessException();
            return InboxMapping.Map(item);
        }
    }
}
