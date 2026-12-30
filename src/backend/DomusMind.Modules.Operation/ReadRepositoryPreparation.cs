using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal static class ReadRepositoryPreparation
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata/preparation/requests/{id:guid}",
        async (Guid id, IQueryDispatcher queries, CancellationToken ct) => await OperationHttp.Run(async () => Results.Ok(await queries.Dispatch(new Query(id), ct))))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryPreparationRequestView>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(Guid Id) : IQuery<RepositoryPreparationRequestView>;
    internal sealed class Handler(ICurrentUser user, IRepositoryOperatorProfile profile, OperatorRepositoryAccess access,
        OperationDbContext db, IRepositoryPreparationWork work, IOperatorNodeExecutionAccess executions, TimeProvider clock)
        : IQueryHandler<Query, RepositoryPreparationRequestView>
    {
        public async Task<RepositoryPreparationRequestView> Handle(Query query, CancellationToken ct)
        {
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current || !await access.PermittedAsync(current.NodeId, ct))
                throw new OperationException(OperationCodes.PreparationForbidden);
            var p = await db.RepositoryPreparations.AsNoTracking().SingleOrDefaultAsync(p => p.Id == query.Id && p.OwnerAccountId == owner
                && p.NodeId == current.NodeId && p.ProfileRevision == current.Revision, ct)
                ?? throw new OperationException(OperationCodes.PreparationNotFound);
            var execution = await executions.ReadAsync(p.RootWorkId, owner, ct);
            var root = p.ConfirmedAt is null ? null : await work.ReadAsync(p.RootWorkId, p.Id, owner, ct);
            var status = p.ConfirmedAt is null ? clock.GetUtcNow() >= p.ExpiresAt ? "Expired" : "AwaitingConfirmation"
                : execution?.State == "Unknown" ? "Unknown"
                : root?.Cancelled == true ? execution is null || execution.ProcessStopped ? "Cancelled" : "Stopping"
                : root is null || root.Status == "failed" || root.DeadlineAt <= clock.GetUtcNow() && root.Status != "completed"
                    ? execution is { ProcessStopped: false } ? "Unknown" : "Failed"
                : execution?.State == "Succeeded" ? root.Status == "completed" && execution.ProcessStopped ? "Succeeded" : "Finishing"
                : execution?.State ?? "Queued";
            RepositoryPreparationReview? review = null;
            if (p.ArtifactJson is not null && p.ArtifactSha256 is not null)
            {
                var artifact = JsonSerializer.Deserialize(p.ArtifactJson, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
                if (!RepositoryArtifactRules.Valid(artifact)) throw new OperationException(OperationCodes.PreparationChanged);
                review = new(p.ArtifactSha256, artifact!.Changes.Select(c => new RepositoryPreparationChangeView(c.Path, c.Kind, c.Before, c.After)).ToArray(),
                    artifact.UntrackedPaths, artifact.Test.Outcome, artifact.Test.Command, artifact.Test.ExitCode, artifact.Test.StartedAt,
                    artifact.Test.FinishedAt, artifact.Test.OutputSha256, artifact.UnverifiedEngineClaims);
            }
            if (profile.Current(owner) != current || !await access.PermittedAsync(current.NodeId, ct))
                throw new OperationException(OperationCodes.PreparationForbidden);
            var stopped = execution?.ProcessStopped ?? (p.ConfirmedAt is null || root?.Cancelled == true
                || root?.Status == "failed" || root?.DeadlineAt <= clock.GetUtcNow());
            return new(PreparationPreview.View(p), status, execution?.Id, stopped,
                execution?.Progress.Select(e => new RepositoryPreparationProgressView(e.Sequence, e.State, e.ObservedAt, e.ReceivedAt)).ToArray() ?? [], review);
        }
    }
}
