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

internal static class RefineInboxProposal
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/inbox/{id:guid}/proposals/{proposalId:guid}/refine",
            async (Guid id, Guid proposalId, RefineInboxProposalRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                try { return Results.Ok(await commands.Dispatch(new Command(id, proposalId, user.UserId!.Value, request), ct)); }
                catch (UnauthorizedAccessException) { return Results.Forbid(); }
                catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
                catch (InvalidOperationException ex) { return Results.Conflict(new { error = ex.Message }); }
            })
        .RequireAuthorization()
        .WithTags("Inbox")
        .Produces<InboxItemModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid InboxItemId, Guid ProposalId, Guid UserId, RefineInboxProposalRequest Changes) : ICommand<InboxItemModel>;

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
            item.Refine(command.ProposalId, command.Changes.Title, command.Changes.Description,
                command.Changes.Date, command.Changes.Time, command.Changes.EndDate,
                command.Changes.EndTime, command.Changes.DueDate, command.Changes.TargetPlanId,
                command.Changes.ReminderMinutesBefore, command.Changes.TargetListId,
                command.Changes.TargetItemId, command.Changes.Quantity);
            await events.WriteAsync([item], ct);
            item.ClearDomainEvents();
            return InboxMapping.Map(item);
        }
    }
}
