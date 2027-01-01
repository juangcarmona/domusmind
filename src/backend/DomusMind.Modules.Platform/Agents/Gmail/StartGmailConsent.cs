using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal static class StartGmailConsent
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/personal/gmail/connections/auth-url",
            async (string? redirectUri, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                (await commands.Dispatch(new Command(user.UserId!.Value, redirectUri), ct)).ToHttp(Results.Ok))
            .RequireAuthorization().WithTags("Personal Gmail")
            .AddEndpointFilter(async (call, next) =>
            {
                call.HttpContext.Response.Headers.CacheControl = "no-store";
                return await next(call);
            })
            .Produces<GmailAuthorizationResponse>().Produces(400).Produces(401).Produces(403).Produces(503);

    internal sealed record Command(Guid Account, string? RedirectUri) : ICommand<CallResult<GmailAuthorizationResponse>>;

    internal sealed class Handler(GmailMailboxConsent consent) : ICommandHandler<Command, CallResult<GmailAuthorizationResponse>>
    {
        public Task<CallResult<GmailAuthorizationResponse>> Handle(Command command, CancellationToken ct) =>
            consent.StartAsync(command.Account, command.RedirectUri, ct);
    }
}
