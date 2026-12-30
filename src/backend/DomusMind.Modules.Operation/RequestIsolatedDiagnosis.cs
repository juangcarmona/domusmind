using System.Security.Claims;
using DomusMind.Agents.Contracts;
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

/// <summary>One immutable execution per root; repeated tool delivery only reads its progress.</summary>
internal static class RequestIsolatedDiagnosis
{
    public const string Path = "/api/agent/operation/isolated-diagnosis";
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost(Path, async (
        ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, ICommandDispatcher commands, CancellationToken ct) =>
    {
        var subject = AgentWorkAccess.SubjectOf(user);
        var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { Kind: IsolatedNodeWork.Kind, OperatorNodeId: not null, WorkDeadline: not null } principal
            || !principal.MayUse(IsolatedNodeWork.Tool)) return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        var result = await commands.Dispatch(new Command(principal), ct);
        if ((await authority.DeriveAsync(subject, ct)).Principal is null
            || !await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        return Results.Ok(result);
    }).RequireAuthorization(AgentWorkAccess.Policy).WithTags("OperationAgent")
        .WithMetadata(new AgentToolRequirement(IsolatedNodeWork.Tool))
        .Produces<IsolatedNodeDiagnosisResponse>().Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Agent) : ICommand<IsolatedNodeDiagnosisResponse>;
    internal sealed class Handler(OperationDbContext db, OperatorNodeExecutionAccess access, IWorkLeases leases,
        IAgentAuthority authority, TimeProvider clock) : ICommandHandler<Command, IsolatedNodeDiagnosisResponse>
    {
        public async Task<IsolatedNodeDiagnosisResponse> Handle(Command command, CancellationToken ct)
        {
            var p = command.Agent;
            if (p.Kind != IsolatedNodeWork.Kind || !p.MayUse(IsolatedNodeWork.Tool) || p.OperatorNodeId is not { } nodeId
                || p.WorkDeadline is not { } deadline || p.RootId != p.ItemId)
                return new("Refused", null);
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({p.RootId.ToString()}))", ct);
            var existing = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.RootWorkId == p.RootId, ct);
            if (existing is not null)
            {
                if (existing.OwnerId != p.MemberId || existing.RootGeneration != p.Generation || existing.TargetNodeId != nodeId)
                    return new("Refused", null);
                if (tx is not null) await tx.CommitAsync(ct);
                return new(existing.EffectiveState(clock.GetUtcNow()).ToString(), existing.Id);
            }
            if (!await leases.IsCurrentAsync(p.ItemId, p.Generation, ct) || !await access.CanExecuteAsync(nodeId, ct))
                return new("Refused", null);
            // The instruction is read from the admitted work, never from a model-supplied tool argument.
            var current = await authority.DeriveAsync(new(p.ItemId, p.Generation), ct);
            if (current.Principal is not { Kind: IsolatedNodeWork.Kind, OperatorQuestion: { Length: > 0 and <= 4096 } } live
                || live.MemberId != p.MemberId || live.OperatorNodeId != nodeId || live.RootId != p.RootId)
                return new("Refused", null);
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"execution-node:" + nodeId.ToString()}))", ct);
            var now = clock.GetUtcNow();
            var until = now.AddSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds);
            if (deadline < until) until = deadline;
            var execution = new NodeExecution
            {
                Id = Guid.NewGuid(), RootWorkId = p.RootId, RootGeneration = p.Generation, OwnerId = p.MemberId,
                TargetNodeId = nodeId, ExecutorNodeId = nodeId, ProfileId = NodeExecutionProtocol.Profile,
                EngineVersion = NodeExecutionProtocol.EngineVersion, ModelName = access.ModelName, CreatedAt = now, NotAfter = until,
                Instruction = live.OperatorQuestion
            };
            execution.SpecificationDigest = OperationHash.Sha256($"{execution.Id:N}|{p.RootId:N}|{p.Generation}|{p.MemberId:N}|{nodeId:N}|{execution.ProfileId}|{execution.EngineVersion}|{execution.ModelName}|{until:O}|{execution.Instruction}");
            var node = await db.Nodes.AsNoTracking().SingleAsync(n => n.Id == nodeId, ct);
            var busy = await db.Executions.AnyAsync(e => e.ExecutorNodeId == nodeId
                && ((e.State == ExecutionState.Queued && e.NotAfter > now) || e.State == ExecutionState.Claimed || e.State == ExecutionState.Starting
                    || e.State == ExecutionState.Running || e.State == ExecutionState.Unknown && !e.ProcessStopped), ct);
            if (!OperatorNodeExecutionAccess.IsReady(node, now) || busy || until <= now) execution.Refuse(now);
            db.Executions.Add(execution);
            await db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);
            return new(execution.State.ToString(), execution.Id);
        }
    }
}
