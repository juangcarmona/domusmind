using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Returns the exact text of a change for the operator to confirm. It stores nothing and queues nothing; it refuses what could
/// never be run (not an action, node not enabled, no usable grant, arguments outside the catalogue). Agent group.
/// </summary>
internal static class ProposeChange
{
    public static void MapAgentEndpoint(RouteGroupBuilder agentGroup) =>
        agentGroup.MapPost(
            "/nodes/{nodeId:guid}/changes/proposals",
            (Guid nodeId, ChangeBody body, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                OperationHttp.Run(async () =>
                    Results.Ok(await dispatcher.Dispatch(new Query(nodeId, body.CapabilityId, body.Arguments ?? []), cancellationToken))));

    internal sealed record ChangeBody(string CapabilityId, Dictionary<string, string>? Arguments);

    internal sealed record Query(Guid NodeId, string CapabilityId, Dictionary<string, string> Arguments) : IQuery<Response>;

    internal sealed record Response(string ChangeText);

    internal sealed class Handler(OperationDbContext db) : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var prepared = await ChangeText.PrepareAsync(db, query.NodeId, query.CapabilityId, query.Arguments, cancellationToken);
            return new Response(prepared.Text);
        }
    }
}
