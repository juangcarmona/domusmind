using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Renews the lease of the claim the work token names. An older generation, or an item no longer claimed, is a 409.</summary>
internal static class HeartbeatWork
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapPost("/heartbeat", async (
                Guid id, HttpContext http, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(http.AgentPrincipal()), cancellationToken)).ToHttp(Results.Ok))
            .NeedsNoTool("Keeps the claimed item alive.")
            .Produces<HeartbeatResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Principal) : ICommand<CallResult<HeartbeatResponse>>;

    internal sealed class Handler(WorkQueue queue) : ICommandHandler<Command, CallResult<HeartbeatResponse>>
    {
        public async Task<CallResult<HeartbeatResponse>> Handle(Command command, CancellationToken cancellationToken)
        {
            var id = new WorkItemId(command.Principal.ItemId);
            if (await queue.HeartbeatAsync(id, command.Principal.Generation, cancellationToken) == LeaseResult.Stale)
                return CallResult<HeartbeatResponse>.Failed(CallStatus.Conflict);

            var renewed = await queue.GetAsync(id, cancellationToken);
            return renewed?.LeaseExpiresAt is { } until
                ? CallResult<HeartbeatResponse>.Ok(new HeartbeatResponse(until))
                : CallResult<HeartbeatResponse>.Failed(CallStatus.Conflict);
        }
    }
}
