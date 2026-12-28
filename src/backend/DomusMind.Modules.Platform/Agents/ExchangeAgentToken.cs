using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Exchanges the agents host's client credentials for a client token that may only claim work (ADR-0022 decision 3).</summary>
internal static class ExchangeAgentToken
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapPost("/token", async (AgentTokenRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(body.ClientId, body.ClientSecret), cancellationToken)).ToHttp(Results.Ok))
            .AllowAnonymous()
            .NeedsNoTool("Signs the agents host in; no item is held yet.")
            .Produces<AgentTokenResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);

    internal sealed record Command(string ClientId, string ClientSecret) : ICommand<CallResult<AgentTokenResponse>>;

    internal sealed class Handler(AgentTokens tokens) : ICommandHandler<Command, CallResult<AgentTokenResponse>>
    {
        public Task<CallResult<AgentTokenResponse>> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!tokens.CredentialsMatch(command.ClientId ?? string.Empty, command.ClientSecret ?? string.Empty))
                return Task.FromResult(CallResult<AgentTokenResponse>.Failed(CallStatus.Unauthorized));
            return Task.FromResult(CallResult<AgentTokenResponse>.Ok(
                new AgentTokenResponse(tokens.IssueClient(command.ClientId!), (int)tokens.Lifetime.TotalSeconds)));
        }
    }
}
