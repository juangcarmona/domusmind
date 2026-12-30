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

internal static class ReportExecutionEvent
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/execution/v1/{id:guid}/events",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionEvent, ct, 2048);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
                Results.Text(JsonSerializer.Serialize(await commands.Dispatch(new Command(OperationHttp.NodeId(http), id, body), ct),
                    NodeExecutionJson.Default.NodeExecutionAcknowledgement), "application/json"), OperationCodes.ExecutionLeaseConflict);
        });

    internal sealed record Command(Guid NodeId, Guid ExecutionId, NodeExecutionEvent Event) : ICommand<NodeExecutionAcknowledgement>;
    internal sealed class Handler(OperationDbContext db, OperatorNodeExecutionAccess access, IAgentAuthority authority,
        IWorkLeases leases, TimeProvider time) : ICommandHandler<Command, NodeExecutionAcknowledgement>
    {
        public async Task<NodeExecutionAcknowledgement> Handle(Command command, CancellationToken ct)
        {
            var execution = await db.Executions.Include(e => e.Progress)
                .SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId, ct)
                ?? throw new OperationException(OperationCodes.ExecutionNotFound);
            var body = command.Event;
            if (body.Generation != execution.Generation || !Enum.TryParse<ExecutionState>(body.State, out var state)
                || !Enum.IsDefined(state) || state.ToString() != body.State)
                throw new OperationException(OperationCodes.ExecutionLeaseConflict);
            var now = time.GetUtcNow();
            if (body.Sequence <= execution.LastSequence)
            {
                if (!execution.Record(body.Sequence, body.Generation, state, body.ProcessStopped, body.ObservedAt, now))
                    throw new OperationException(OperationCodes.ExecutionLeaseConflict);
                await db.SaveChangesAsync(ct);
                return new(execution.LastSequence);
            }
            var current = await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, access, ct);
            if (!current) execution.RequestStop(now);
            if ((!current && state != ExecutionState.Cancelled) ||
                !execution.Record(body.Sequence, body.Generation, state, body.ProcessStopped, body.ObservedAt, now))
            {
                execution.Expire(now);
                await db.SaveChangesAsync(ct);
                throw new OperationException(OperationCodes.ExecutionLeaseConflict);
            }
            await db.SaveChangesAsync(ct);
            return new(execution.LastSequence);
        }
    }
}
