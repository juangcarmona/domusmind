using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Inbox;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox;

internal static class RejectInboxProposal
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/inbox/{id:guid}/proposals/{proposalId:guid}/reject",
            async (Guid id, Guid proposalId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                try { return Results.Ok(await commands.Dispatch(new Command(id, proposalId, user.UserId!.Value), ct)); }
                catch (UnauthorizedAccessException) { return Results.Forbid(); }
                catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
                catch (InvalidOperationException ex) { return Results.Conflict(new { error = ex.Message }); }
            })
        .RequireAuthorization()
        .WithTags("Inbox")
        .Produces<InboxItemModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid InboxItemId, Guid ProposalId, Guid UserId) : ICommand<InboxItemModel>;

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
            item.Reject(command.ProposalId);
            await events.WriteAsync([item], ct);
            item.ClearDomainEvents();
            return InboxMapping.Map(item);
        }
    }
}
