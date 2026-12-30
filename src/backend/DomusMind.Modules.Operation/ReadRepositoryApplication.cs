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

internal static class ReadRepositoryApplication
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata/application/requests/{id:guid}",
        async (Guid id, IQueryDispatcher queries, CancellationToken ct) => await OperationHttp.Run(async () => Results.Ok(await queries.Dispatch(new Query(id), ct))))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryApplicationRequestView>().Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound);
    internal sealed record Query(Guid Id) : IQuery<RepositoryApplicationRequestView>;
    internal sealed class Handler(ICurrentUser user, IRepositoryApplicationProfile profile, OperatorApplicationAccess access,
        ApplicationPreparationEvidence evidence, OperationDbContext db, IRepositoryApplicationWork work,
        IOperatorNodeExecutionAccess executions, TimeProvider clock) : IQueryHandler<Query, RepositoryApplicationRequestView>
    {
        public async Task<RepositoryApplicationRequestView> Handle(Query query, CancellationToken ct)
        {
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current || !await access.PermittedAsync(current.NodeId, ct))
                throw new OperationException(OperationCodes.ApplicationForbidden);
            var p = await db.RepositoryApplications.AsNoTracking().SingleOrDefaultAsync(p => p.Id == query.Id && p.OwnerAccountId == owner
                && p.NodeId == current.NodeId && p.ProfileRevision == current.Revision, ct) ?? throw new OperationException(OperationCodes.ApplicationNotFound);
            if (await evidence.ReadAsync(p.PreparationId, owner, current.NodeId, ct) is null) throw new OperationException(OperationCodes.ApplicationForbidden);
            var execution = await executions.ReadAsync(p.RootWorkId, owner, ct);
            var root = p.ConfirmedAt is null ? null : await work.ReadAsync(p.RootWorkId, p.Id, owner, ct);
            var receipt = p.ReceiptJson is null ? null : JsonSerializer.Deserialize(p.ReceiptJson, RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
            var status = p.ConfirmedAt is null ? clock.GetUtcNow() >= p.ExpiresAt ? "Expired" : "AwaitingConfirmation"
                : execution?.State == "Unknown" || receipt?.Outcome == "unknown" ? "Unknown"
                : receipt?.Outcome == "refused" ? "Refused"
                : root?.Cancelled == true ? execution is null || execution.ProcessStopped ? "Cancelled" : "Stopping"
                : root is null || root.Status == "failed" || root.DeadlineAt <= clock.GetUtcNow() && root.Status != "completed"
                    ? execution is { ProcessStopped: false } ? "Unknown" : "Failed"
                : execution is { State: "Succeeded", ProcessStopped: true } && receipt?.Outcome == "applied"
                    ? root.Status == "completed" ? "Succeeded" : "Finishing" : execution?.State ?? "Queued";
            if (profile.Current(owner) != current || !await access.PermittedAsync(current.NodeId, ct)
                || await evidence.ReadAsync(p.PreparationId, owner, current.NodeId, ct) is null) throw new OperationException(OperationCodes.ApplicationForbidden);
            return new(ApplicationPreview.View(p), status, execution?.Id, execution?.ProcessStopped ?? (p.ConfirmedAt is null || root?.Cancelled == true),
                receipt is null ? null : new(receipt.Outcome, receipt.OperationFinished, receipt.ObservedSha256, receipt.ObservedBaseRevision, receipt.ObservedAt));
        }
    }
}
