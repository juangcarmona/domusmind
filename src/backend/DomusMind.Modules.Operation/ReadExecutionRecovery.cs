using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Cleanup metadata only: no instruction or launch offer is returned after a node restart.</summary>
internal static class ReadExecutionRecovery
{
    public static void MapEndpoints(RouteGroupBuilder nodes)
    {
        nodes.MapGet("/node/execution/v1/recovery", (HttpContext http, IQueryDispatcher queries, CancellationToken ct) => Run(null, http, queries, ct));
        nodes.MapGet("/node/execution/v1/recovery/{id:guid}", (Guid id, HttpContext http, IQueryDispatcher queries, CancellationToken ct) => Run(id, http, queries, ct));
    }

    public static void MapRepositoryEndpoints(RouteGroupBuilder nodes)
    {
        nodes.MapGet("/node/preparation/v1/recovery", (HttpContext http, IQueryDispatcher queries, CancellationToken ct) => Run(null, http, queries, ct, RepositoryPreparationProtocol.Profile));
        nodes.MapGet("/node/preparation/v1/recovery/{id:guid}", (Guid id, HttpContext http, IQueryDispatcher queries, CancellationToken ct) => Run(id, http, queries, ct, RepositoryPreparationProtocol.Profile));
    }

    public static void MapApplicationEndpoints(RouteGroupBuilder nodes)
    {
        nodes.MapGet("/node/application/v1/recovery", (HttpContext http, IQueryDispatcher queries, CancellationToken ct) => Run(null, http, queries, ct, RepositoryApplicationProtocol.Profile));
        nodes.MapGet("/node/application/v1/recovery/{id:guid}", (Guid id, HttpContext http, IQueryDispatcher queries, CancellationToken ct) => Run(id, http, queries, ct, RepositoryApplicationProtocol.Profile));
    }

    private static async Task<IResult> Run(Guid? id, HttpContext http, IQueryDispatcher queries, CancellationToken ct, string profile = NodeExecutionProtocol.Profile) =>
        Results.Text(JsonSerializer.Serialize(await queries.Dispatch(new Query(OperationHttp.NodeId(http), id, profile), ct),
            NodeExecutionJson.Default.NodeExecutionRecoveryArray), "application/json");

    internal sealed record Query(Guid NodeId, Guid? ExecutionId, string Profile = NodeExecutionProtocol.Profile) : IQuery<NodeExecutionRecovery[]>;
    internal sealed class Handler(OperationDbContext db, TimeProvider time) : IQueryHandler<Query, NodeExecutionRecovery[]>
    {
        public async Task<NodeExecutionRecovery[]> Handle(Query query, CancellationToken ct)
        {
            var records = db.Executions.AsNoTracking().Where(e => e.ExecutorNodeId == query.NodeId && e.ProfileId == query.Profile);
            records = query.ExecutionId is { } id ? records.Where(e => e.Id == id)
                : records.Where(e => e.Generation > 0 && !e.ProcessStopped);
            var rows = await records.OrderBy(e => e.CreatedAt).Take(32).ToListAsync(ct);
            return rows.Select(e =>
            {
                var state = e.EffectiveState(time.GetUtcNow());
                return new NodeExecutionRecovery(e.Id, e.Generation, state.ToString(),
                    e.StopRequested || state != e.State, e.ProcessStopped, e.LastSequence);
            }).ToArray();
        }
    }
}
