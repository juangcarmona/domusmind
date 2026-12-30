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

internal static class ClaimRepositoryApplication
{
    public const string Path = "/node/application/v1/claim";
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost(Path, async (HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
    {
        var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionPoll, ct, 2048);
        return body is null ? Results.BadRequest() : await OperationHttp.Run(async () => Results.Text(JsonSerializer.Serialize(
            await commands.Dispatch(new Command(OperationHttp.NodeId(http), body), ct), RepositoryApplicationJson.Default.RepositoryApplicationDelivery), "application/json"));
    });
    internal sealed record Command(Guid NodeId, NodeExecutionPoll Poll) : ICommand<RepositoryApplicationDelivery>;
    internal sealed class Handler(OperationDbContext db, OperatorApplicationAccess applications, OperatorNodeExecutionAccess diagnoses,
        IAgentAuthority authority, IWorkLeases leases, TimeProvider clock) : ICommandHandler<Command, RepositoryApplicationDelivery>
    {
        public async Task<RepositoryApplicationDelivery> Handle(Command command, CancellationToken ct)
        {
            RepositoryApplicationDelivery Empty() => new(1, null);
            if (command.Poll.ProtocolVersion != 1 || command.Poll.Profile != RepositoryApplicationProtocol.Profile
                || command.Poll.EngineVersion != RepositoryApplicationProtocol.Operation) return Empty();
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"execution-node:" + command.NodeId.ToString()}))", ct);
            await GrantCheck.EnabledNodeAsync(db, command.NodeId, ct);
            var active = await db.Executions.Where(e => e.ExecutorNodeId == command.NodeId && (e.State == ExecutionState.Claimed
                || e.State == ExecutionState.Starting || e.State == ExecutionState.Running || e.State == ExecutionState.Unknown && !e.ProcessStopped))
                .OrderBy(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            if (active is not null) { active.Expire(clock.GetUtcNow()); await db.SaveChangesAsync(ct); if (tx is not null) await tx.CommitAsync(ct); return Empty(); }
            var e = await db.Executions.Where(e => e.ExecutorNodeId == command.NodeId && e.ProfileId == RepositoryApplicationProtocol.Profile
                && e.State == ExecutionState.Queued).OrderBy(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            if (e is null) return Empty();
            var now = clock.GetUtcNow(); e.Expire(now);
            var enrollment = await applications.EnrollmentAsync(command.NodeId, ct);
            var plan = await db.RepositoryApplications.AsNoTracking().SingleAsync(p => p.RootWorkId == e.RootWorkId, ct);
            var scope = ApplicationPreview.View(plan).Scope;
            var current = await ExecutionAuthority.IsCurrentAsync(e, authority, leases, diagnoses, ct);
            if (!e.IsTerminal && (!current
                || enrollment is not null && scope.BeforeSha256 != enrollment.Target.CurrentSha256)) e.Refuse(now);
            var claimed = enrollment is not null && e.Claim(now, TimeSpan.FromSeconds(15)); await db.SaveChangesAsync(ct);
            if (claimed && !await ExecutionAuthority.IsCurrentAsync(e, authority, leases, diagnoses, ct))
            { e.RefuseUndeliveredClaim(clock.GetUtcNow()); await db.SaveChangesAsync(ct); claimed = false; }
            if (tx is not null) await tx.CommitAsync(ct);
            return claimed ? new(1, new(new(e.Id, e.Generation, command.NodeId, e.ProfileId, e.EngineVersion, e.SpecificationDigest,
                e.Instruction, e.LeaseUntil!.Value, e.NotAfter), scope.PreparationExecutionId, scope.ArtifactSha256, scope.TargetId,
                scope.TargetRevision, scope.RuntimeSha256, scope.PolicySha256, scope.BeforeSha256, scope.AfterSha256)) : Empty();
        }
    }
}
