using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Inbox;

internal static class CaptureInboxItem
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/inbox", async (CaptureInboxItemRequest request, ICurrentUser user,
            ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var item = await commands.Dispatch(new Command(request.FamilyId, request.Text,
                    user.UserId!.Value), ct);
                return Results.Created($"/api/inbox/{item.InboxItemId}", item);
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
        })
        .RequireAuthorization()
        .WithTags("Inbox")
        .Produces<InboxItemModel>(StatusCodes.Status201Created);

    internal sealed record Command(Guid FamilyId, string Text, Guid UserId) : ICommand<InboxItemModel>;

    internal sealed class Handler(InboxDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService auth) : ICommandHandler<Command, InboxItemModel>
    {
        public async Task<InboxItemModel> Handle(Command command, CancellationToken ct)
        {
            if (!await auth.CanAccessFamilyAsync(command.UserId, command.FamilyId, ct))
                throw new UnauthorizedAccessException();
            var item = InboxItem.Capture(InboxItemId.New(), FamilyId.From(command.FamilyId),
                command.UserId, command.Text, DateTime.UtcNow);
            db.Set<InboxItem>().Add(item);
            await events.WriteAsync([item], ct);
            item.ClearDomainEvents();
            return DomusMind.Application.Features.Inbox.InboxMapping.Map(item);
        }
    }
}
