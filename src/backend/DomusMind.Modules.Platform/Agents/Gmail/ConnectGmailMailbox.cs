using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal static class ConnectGmailMailbox
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/personal/gmail/connections",
            async (ConnectGmailRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                (await commands.Dispatch(new Command(user.UserId!.Value, request), ct)).ToHttp(Results.Ok))
            .RequireAuthorization().WithTags("Personal Gmail")
            .AddEndpointFilter(async (call, next) =>
            {
                call.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(call);
            })
            .Produces<GmailMailboxResponse>().Produces(400).Produces(401).Produces(403).Produces(409).Produces(503);

    internal sealed record Command(Guid Account, ConnectGmailRequest Request) : ICommand<CallResult<GmailMailboxResponse>>;

    internal sealed class Handler(GmailMailboxConsent consent) : ICommandHandler<Command, CallResult<GmailMailboxResponse>>
    {
        public Task<CallResult<GmailMailboxResponse>> Handle(Command command, CancellationToken ct) =>
            consent.CompleteAsync(command.Account, command.Request, ct);
    }
}
