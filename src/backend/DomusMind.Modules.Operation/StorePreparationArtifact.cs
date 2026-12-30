using System.Security.Cryptography;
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

/// <summary>Retain attributable captures even after lost authority; attaching a successful receipt is a separate command.</summary>
internal static class StorePreparationArtifact
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost("/node/preparation/v1/{id:guid}/artifact",
        async (Guid id, HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, RepositoryPreparationJson.Default.RepositoryArtifactUpload, ct, 9 * 1024 * 1024);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                var node = OperationHttp.NodeId(http);
                await commands.Dispatch(new Command(node, id, body), ct);
                var attached = await commands.Dispatch(new AttachPreparationReceipt.Command(node, id, body.Generation, body.ArtifactSha256), ct);
                return Results.Text(JsonSerializer.Serialize(new RepositoryArtifactAccepted(attached),
                    RepositoryPreparationJson.Default.RepositoryArtifactAccepted), "application/json");
            }, OperationCodes.PreparationChanged);
        });

    internal sealed record Command(Guid NodeId, Guid ExecutionId, RepositoryArtifactUpload Upload) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, PreparationMutation mutations, IEventLogWriter events, TimeProvider clock)
        : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var upload = command.Upload;
            var execution = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.Id == command.ExecutionId
                && e.ExecutorNodeId == command.NodeId && e.ProfileId == RepositoryPreparationProtocol.Profile, ct);
            if (execution is null || execution.Generation <= 0 || execution.Generation != upload.Generation
                || execution.TargetNodeId != command.NodeId || !RepositoryArtifactRules.Valid(upload.Artifact)
                || upload.Artifact.ExecutionId != execution.Id) throw new OperationException(OperationCodes.PreparationChanged);
            var id = await db.RepositoryPreparations.AsNoTracking().Where(p => p.RootWorkId == execution.RootWorkId && p.OwnerAccountId == execution.OwnerId)
                .Select(p => p.Id).SingleAsync(ct);
            await using var mutation = await mutations.BeginAsync(id, ct);
            var preparation = await db.RepositoryPreparations.SingleAsync(p => p.Id == id, ct);
            var scope = PreparationPreview.View(preparation).Scope;
            var a = upload.Artifact;
            if (a.WorkspaceId != scope.WorkspaceId || a.SourceSha256 != scope.SourceSha256 || a.BaseRevision != scope.BaseRevision
                || a.RepositoryFullName != scope.RepositoryFullName || a.RepositoryId != scope.RepositoryId
                || a.Test.RecipeSha256 != scope.TestRecipeSha256 || !a.AllowedPaths.Order(StringComparer.Ordinal).SequenceEqual(scope.AllowedPaths))
                throw new OperationException(OperationCodes.PreparationChanged);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(a, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
            var digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
            if (bytes.Length > RepositoryPreparationProtocol.MaximumArtifactBytes || digest != upload.ArtifactSha256
                || !preparation.Capture(execution.Id, digest, System.Text.Encoding.UTF8.GetString(bytes), clock.GetUtcNow()))
                throw new OperationException(OperationCodes.PreparationChanged);
            await events.WriteAsync([preparation], ct); preparation.ClearDomainEvents();
            await mutation.CommitAsync(ct);
            return Done.Instance;
        }
    }
}
