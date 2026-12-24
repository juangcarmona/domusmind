using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Owl reads the outcome of a part it delegated, by the key it used. The answer is returned only when the part completed and
/// the request is still live: a cancelled request shows nothing (BR-AGENT-WORK-IS-GRANTED).
/// </summary>
internal static class ReadChildResult
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapAgentRoutes().MapWorkItemRoutes().MapGet("/delegations/{key}", async (
                Guid id, string key, HttpContext http, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(http.AgentPrincipal(), key), cancellationToken)).ToHttp(Results.Ok))
            .RequireTool(ToolNames.ReadSpecialistResult)
            .Produces<ChildResultResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(AgentPrincipal Principal, string Key) : IQuery<CallResult<ChildResultResponse>>;

    internal sealed class Handler(WorkQueue queue) : IQueryHandler<Query, CallResult<ChildResultResponse>>
    {
        public Task<CallResult<ChildResultResponse>> Handle(Query query, CancellationToken cancellationToken)
        {
            _ = queue;
            throw new NotImplementedException();
        }
    }
}
