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

internal static class RenewNodeExecution
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/execution/v1/{id:guid}/heartbeat",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionHeartbeat, ct, 2048);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
                Results.Text(JsonSerializer.Serialize(await commands.Dispatch(new Command(OperationHttp.NodeId(http), id, body), ct),
                    NodeExecutionJson.Default.NodeExecutionContinuation), "application/json"), OperationCodes.ExecutionLeaseConflict);
        });

    internal sealed record Command(Guid NodeId, Guid ExecutionId, NodeExecutionHeartbeat Body) : ICommand<NodeExecutionContinuation>;
    internal sealed class Handler(OperationDbContext db, OperatorNodeExecutionAccess access, IAgentAuthority authority,
        IWorkLeases leases, TimeProvider time) : ICommandHandler<Command, NodeExecutionContinuation>
    {
        public async Task<NodeExecutionContinuation> Handle(Command command, CancellationToken ct)
        {
            var execution = await db.Executions.SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId, ct)
                ?? throw new OperationException(OperationCodes.ExecutionNotFound);
            if (execution.Generation != command.Body.Generation || command.Body.LastAcknowledgedSequence < 0
                || command.Body.LastAcknowledgedSequence > execution.LastSequence)
                throw new OperationException(OperationCodes.ExecutionLeaseConflict);
            var now = time.GetUtcNow();
            execution.Expire(now);
            if (!execution.IsTerminal && !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, access, ct))
                execution.RequestStop(now);
            var current = execution.Renew(command.Body.Generation, now, TimeSpan.FromSeconds(NodeExecutionProtocol.LeaseSeconds));
            await db.SaveChangesAsync(ct);
            return new(current, execution.StopRequested || execution.IsTerminal, current ? execution.LeaseUntil : null, execution.LastSequence);
        }
    }
}
