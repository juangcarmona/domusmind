using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal static class ClaimNodeExecution
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost(NodeExecutionProtocol.ClaimPath,
        async (HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionPoll, ct, 2048);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
                Results.Text(JsonSerializer.Serialize(await commands.Dispatch(new Command(OperationHttp.NodeId(http), body), ct),
                    NodeExecutionJson.Default.NodeExecutionDelivery), "application/json"), OperationCodes.ExecutionLeaseConflict);
        });

    internal sealed record Command(Guid NodeId, NodeExecutionPoll Poll) : ICommand<NodeExecutionDelivery>;
    internal sealed class Handler(OperationDbContext db, OperatorNodeExecutionAccess access, IAgentAuthority authority,
        IWorkLeases leases, TimeProvider time) : ICommandHandler<Command, NodeExecutionDelivery>
    {
        public async Task<NodeExecutionDelivery> Handle(Command command, CancellationToken ct)
        {
            NodeExecutionDelivery Empty() => new(NodeExecutionProtocol.Version, null);
            if (!NodeExecutionProtocol.Supports(command.Poll)) return Empty();
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"execution-node:" + command.NodeId.ToString()}))", ct);
            var node = await GrantCheck.EnabledNodeAsync(db, command.NodeId, ct);
            var active = await db.Executions.Where(e => e.ExecutorNodeId == command.NodeId
                && (e.State == ExecutionState.Claimed || e.State == ExecutionState.Starting || e.State == ExecutionState.Running
                    || e.State == ExecutionState.Unknown && !e.ProcessStopped)).OrderBy(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            if (active is not null)
            {
                active.Expire(time.GetUtcNow());
                await db.SaveChangesAsync(ct);
                if (tx is not null) await tx.CommitAsync(ct);
                return Empty();
            }
            var execution = await db.Executions.Where(e => e.ExecutorNodeId == command.NodeId && e.ProfileId == NodeExecutionProtocol.Profile && e.State == ExecutionState.Queued)
                .OrderBy(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            if (execution is null) return Empty();
            var now = time.GetUtcNow();
            execution.Expire(now);
            if (!execution.IsTerminal && (!OperatorNodeExecutionAccess.IsReady(node, now)
                || !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, access, ct))) execution.Refuse(now);
            var claimed = execution.Claim(now, TimeSpan.FromSeconds(NodeExecutionProtocol.LeaseSeconds));
            await db.SaveChangesAsync(ct);
            if (claimed && (execution.NotAfter <= time.GetUtcNow()
                || !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, access, ct)))
            {
                execution.RefuseUndeliveredClaim(time.GetUtcNow());
                await db.SaveChangesAsync(ct);
                claimed = false;
            }
            if (tx is not null) await tx.CommitAsync(ct);
            return !claimed ? Empty() : new(NodeExecutionProtocol.Version, new(execution.Id, execution.Generation,
                execution.TargetNodeId, execution.ProfileId, execution.EngineVersion, execution.SpecificationDigest,
                execution.Instruction, execution.LeaseUntil!.Value, execution.NotAfter));
        }
    }
}
