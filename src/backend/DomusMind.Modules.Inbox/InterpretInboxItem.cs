using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Application.Features.Inbox;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox;

internal static class InterpretInboxItem
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/inbox/{id:guid}/interpret", async (Guid id, ICurrentUser user,
            ICommandDispatcher commands, CancellationToken ct) =>
        {
            try { return Results.Ok(await commands.Dispatch(new Command(id, user.UserId!.Value), ct)); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
            catch (ChatAssistantUnavailableException)
            {
                return Results.Json(new { error = "No configured provider could interpret this Inbox note. The captured note is still saved." }, statusCode: 503);
            }
        })
        .RequireAuthorization()
        .WithTags("Inbox")
        .Produces<InboxItemModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid InboxItemId, Guid UserId) : ICommand<InboxItemModel>;

    internal sealed class Handler(InboxDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService auth, IInboxInterpreter interpreter)
        : ICommandHandler<Command, InboxItemModel>
    {
        public async Task<InboxItemModel> Handle(Command command, CancellationToken ct)
        {
            var itemId = InboxItemId.From(command.InboxItemId);
            var item = await db.Set<InboxItem>().Include(x => x.Proposals)
                .SingleOrDefaultAsync(x => x.Id == itemId, ct)
                ?? throw new KeyNotFoundException("Inbox item was not found.");
            if (!await auth.CanAccessFamilyAsync(command.UserId, item.FamilyId.Value, ct))
                throw new UnauthorizedAccessException();
            var interpretation = await interpreter.InterpretAsync(item.FamilyId.Value, item.RawText, ct);
            var proposals = interpretation.Proposals.Select(p => InboxProposal.Create(
                p.Type, p.Title, p.Description, p.Date, p.Time, p.EndDate, p.EndTime, p.DueDate,
                p.UnresolvedDetails, p.TargetPlanTitle, p.ReminderMinutesBefore));
            item.SetProposals(proposals, interpretation.ProviderName, interpretation.Hosting,
                interpretation.FallbackOccurred);
            await events.WriteAsync([item], ct);
            item.ClearDomainEvents();
            return InboxMapping.Map(item);
        }
    }
}
