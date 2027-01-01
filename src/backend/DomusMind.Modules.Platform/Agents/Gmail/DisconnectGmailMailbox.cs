using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal static class DisconnectGmailMailbox
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete("/api/personal/gmail/connections/{id:guid}",
            async (Guid id, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                (await commands.Dispatch(new Command(user.UserId!.Value, id), ct)).ToHttp(_ => Results.NoContent()))
            .RequireAuthorization().WithTags("Personal Gmail")
            .Produces(204).Produces(401).Produces(403).Produces(404);

    internal sealed record Command(Guid Account, Guid ConnectionId) : ICommand<CallResult<bool>>;

    internal sealed class Handler(GmailMailboxOwnership ownership) : ICommandHandler<Command, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Command command, CancellationToken ct)
        {
            if (await ownership.FindAdultAsync(command.Account, ct) is not { } owner)
                return CallResult<bool>.Failed(CallStatus.Forbidden);
            return await ownership.Mailboxes(owner).Where(row => row.Id == command.ConnectionId).ExecuteDeleteAsync(ct) == 1
                ? CallResult<bool>.Ok(true) : CallResult<bool>.Failed(CallStatus.NotFound);
        }
    }
}
