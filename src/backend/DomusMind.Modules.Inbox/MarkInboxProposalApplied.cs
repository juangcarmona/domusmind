using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Inbox;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox;

internal static class MarkInboxProposalApplied
{
    internal sealed record Command(Guid InboxItemId, Guid ProposalId, Guid ResultId, Guid UserId)
        : ICommand<InboxItemModel>;

    internal sealed class Handler(InboxDbContext db, IEventLogWriter events, IFamilyAuthorizationService auth)
        : ICommandHandler<Command, InboxItemModel>
    {
        public async Task<InboxItemModel> Handle(Command command, CancellationToken ct)
        {
            var item = await db.Set<InboxItem>().Include(x => x.Proposals)
                .SingleOrDefaultAsync(x => x.Id == InboxItemId.From(command.InboxItemId), ct)
                ?? throw new KeyNotFoundException("Inbox item was not found.");
            if (!await auth.CanAccessFamilyAsync(command.UserId, item.FamilyId.Value, ct))
                throw new UnauthorizedAccessException();
            item.MarkApplied(command.ProposalId, command.ResultId);
            await events.WriteAsync([item], ct);
            item.ClearDomainEvents();
            return InboxMapping.Map(item);
        }
    }
}
