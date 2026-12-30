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

internal static class ClaimRepositoryPreparation
{
    public const string Path = "/node/preparation/v1/claim";
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost(Path, async (HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
    {
        var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionPoll, ct, 2048);
        return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            Results.Text(JsonSerializer.Serialize(await commands.Dispatch(new Command(OperationHttp.NodeId(http), body), ct),
                RepositoryPreparationJson.Default.RepositoryPreparationDelivery), "application/json"));
    });

    internal sealed record Command(Guid NodeId, NodeExecutionPoll Poll) : ICommand<RepositoryPreparationDelivery>;
    internal sealed class Handler(OperationDbContext db, OperatorRepositoryAccess repositories, OperatorNodeExecutionAccess diagnoses,
        IAgentAuthority authority, IWorkLeases leases, TimeProvider clock) : ICommandHandler<Command, RepositoryPreparationDelivery>
    {
        public async Task<RepositoryPreparationDelivery> Handle(Command command, CancellationToken ct)
        {
            RepositoryPreparationDelivery Empty() => new(1, null);
            if (command.Poll.ProtocolVersion != 1 || command.Poll.Profile != RepositoryPreparationProtocol.Profile
                || command.Poll.EngineVersion != NodeExecutionProtocol.EngineVersion) return Empty();
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"execution-node:" + command.NodeId.ToString()}))", ct);
            await GrantCheck.EnabledNodeAsync(db, command.NodeId, ct);
            var active = await db.Executions.Where(e => e.ExecutorNodeId == command.NodeId &&
                (e.State == ExecutionState.Claimed || e.State == ExecutionState.Starting || e.State == ExecutionState.Running
                    || e.State == ExecutionState.Unknown && !e.ProcessStopped)).OrderBy(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            if (active is not null)
            {
                active.Expire(clock.GetUtcNow()); await db.SaveChangesAsync(ct);
                if (tx is not null) await tx.CommitAsync(ct);
                return Empty();
            }
            var execution = await db.Executions.Where(e => e.ExecutorNodeId == command.NodeId
                && e.ProfileId == RepositoryPreparationProtocol.Profile && e.State == ExecutionState.Queued)
                .OrderBy(e => e.CreatedAt).FirstOrDefaultAsync(ct);
            if (execution is null) return Empty();
            var now = clock.GetUtcNow(); execution.Expire(now);
            var enrollment = await repositories.EnrollmentAsync(command.NodeId, ct);
            if (!execution.IsTerminal && (enrollment is null || !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, diagnoses, ct)))
                execution.Refuse(now);
            var claimed = execution.Claim(now, TimeSpan.FromSeconds(15));
            await db.SaveChangesAsync(ct);
            if (claimed && !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, diagnoses, ct))
            { execution.RefuseUndeliveredClaim(clock.GetUtcNow()); await db.SaveChangesAsync(ct); claimed = false; }
            if (tx is not null) await tx.CommitAsync(ct);
            if (!claimed) return Empty();
            return new(1, new(new(execution.Id, execution.Generation, command.NodeId, execution.ProfileId, execution.EngineVersion,
                execution.SpecificationDigest, execution.Instruction, execution.LeaseUntil!.Value, execution.NotAfter),
                enrollment!.Workspace.WorkspaceId, enrollment.Workspace.SourceSha256, enrollment.RuntimeHash,
                enrollment.PolicyHash, enrollment.Workspace.TestRecipeSha256));
        }
    }
}
