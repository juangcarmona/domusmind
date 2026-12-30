using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal static class StoreExecutionArtifact
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/execution/v1/{id:guid}/artifact",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionArtifact, ct, 131072);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                await commands.Dispatch(new Command(OperationHttp.NodeId(http), id, body), ct);
                return Results.NoContent();
            }, OperationCodes.ExecutionLeaseConflict);
        });

    internal sealed record Command(Guid NodeId, Guid ExecutionId, NodeExecutionArtifact Artifact) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, OperatorNodeExecutionAccess access, IAgentAuthority authority,
        IWorkLeases leases, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var execution = await db.Executions.SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId, ct)
                ?? throw new OperationException(OperationCodes.ExecutionNotFound);
            var node = await db.Nodes.AsNoTracking().SingleAsync(n => n.Id == command.NodeId, ct);
            var artifact = command.Artifact;
            if (execution.ProfileId != NodeExecutionProtocol.Profile || !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, access, ct)
                || artifact.Generation != execution.Generation || !ExecutionEvidence.IsValid(execution.Id, node.Name, artifact.Evidence)
                || !execution.AttachArtifact(artifact.Generation, JsonSerializer.Serialize(artifact.Evidence, NodeExecutionJson.Default.NodeResultArray),
                    artifact.Interpretation, time.GetUtcNow()))
                throw new OperationException(OperationCodes.ExecutionLeaseConflict);
            await db.SaveChangesAsync(ct);
            return Done.Instance;
        }
    }
}
