using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>A witnessed cleanup receipt resolves process ownership, never grants another launch or publishes an answer.</summary>
internal static class ConfirmExecutionStopped
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/execution/v1/{id:guid}/stopped",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionStopped, ct, 2048);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                await commands.Dispatch(new Command(OperationHttp.NodeId(http), id, body.Generation), ct);
                return Results.NoContent();
            }, OperationCodes.ExecutionLeaseConflict);
        });

    internal sealed record Command(Guid NodeId, Guid ExecutionId, long Generation) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var execution = await db.Executions.SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId, ct)
                ?? throw new OperationException(OperationCodes.ExecutionNotFound);
            if (command.Generation < 1 || command.Generation != execution.Generation)
                throw new OperationException(OperationCodes.ExecutionLeaseConflict);
            execution.MarkUnknown(time.GetUtcNow());
            execution.ReconcileStopped(command.Generation, time.GetUtcNow());
            await db.SaveChangesAsync(ct);
            return Done.Instance;
        }
    }
}
