using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using IEventLogWriter = DomusMind.Application.Abstractions.Persistence.IEventLogWriter;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Late evidence remains attributable after lost authority; execution completion is a separate command.</summary>
internal static class StoreApplicationReceipt
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/application/v1/{id:guid}/receipt",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, RepositoryApplicationJson.Default.RepositoryApplicationReceiptUpload, ct, 16384);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                var node = OperationHttp.NodeId(http); await commands.Dispatch(new Command(node, id, body), ct);
                var attached = await commands.Dispatch(new AttachApplicationReceipt.Command(node, id, body.Generation), ct);
                return Results.Text(JsonSerializer.Serialize(new RepositoryApplicationReceiptAccepted(attached),
                    RepositoryApplicationJson.Default.RepositoryApplicationReceiptAccepted), "application/json");
            }, OperationCodes.ApplicationChanged);
        });
    internal sealed record Command(Guid NodeId, Guid ExecutionId, RepositoryApplicationReceiptUpload Upload) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, RepositoryMutation mutations, IEventLogWriter events, TimeProvider clock) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var r = command.Upload.Receipt;
            var execution = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.Id == command.ExecutionId
                && e.ExecutorNodeId == command.NodeId && e.ProfileId == RepositoryApplicationProtocol.Profile, ct);
            if (execution is null || execution.Generation <= 0 || execution.Generation != command.Upload.Generation
                || execution.TargetNodeId != command.NodeId || !RepositoryApplicationRules.Receipt(r)
                || r.ExecutionId != execution.Id || r.Generation != execution.Generation) throw new OperationException(OperationCodes.ApplicationChanged);
            var id = await db.RepositoryApplications.AsNoTracking().Where(p => p.RootWorkId == execution.RootWorkId && p.OwnerAccountId == execution.OwnerId)
                .Select(p => p.Id).SingleAsync(ct);
            await using var mutation = await mutations.BeginAsync(id, ct);
            var p = await db.RepositoryApplications.SingleAsync(p => p.Id == id, ct); var scope = ApplicationPreview.View(p).Scope;
            if (r.PreparationExecutionId != scope.PreparationExecutionId || r.ArtifactSha256 != scope.ArtifactSha256
                || r.TargetId != scope.TargetId || r.TargetRevision != scope.TargetRevision || r.BaseRevision != scope.BaseRevision
                || r.SourcePath != scope.SourcePath || r.BeforeSha256 != scope.BeforeSha256 || r.AfterSha256 != scope.AfterSha256)
                throw new OperationException(OperationCodes.ApplicationChanged);
            var json = JsonSerializer.Serialize(r, RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
            if (!p.Observe(execution.Id, OperationHash.Sha256(json), json, clock.GetUtcNow())) throw new OperationException(OperationCodes.ApplicationChanged);
            await events.WriteAsync([p], ct); p.ClearDomainEvents(); await mutation.CommitAsync(ct); return Done.Instance;
        }
    }
}
