using System.Security.Claims;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>One no-argument typed tool derives its preparation from the confirmed root. It cannot confirm or apply anything.</summary>
internal static class RequestRepositoryPreparation
{
    public const string Path = "/api/agent/operation/repository-preparation";
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost(Path, async (
        ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, ICommandDispatcher commands, CancellationToken ct) =>
    {
        var subject = AgentWorkAccess.SubjectOf(user);
        var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { Kind: RepositoryPreparationWork.Kind, RepositoryPreparationId: not null } principal
            || !principal.MayUse(RepositoryPreparationWork.Tool)) return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        var result = await commands.Dispatch(new Command(principal), ct);
        if ((await authority.DeriveAsync(subject, ct)).Principal is null
            || !await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        return Results.Ok(result);
    }).RequireAuthorization(AgentWorkAccess.Policy).WithTags("OperationAgent")
        .WithMetadata(new AgentToolRequirement(RepositoryPreparationWork.Tool))
        .Produces<RepositoryPreparationProgress>().Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Agent) : ICommand<RepositoryPreparationProgress>;
    internal sealed class Handler(OperationDbContext db, OperatorRepositoryAccess access, IWorkLeases leases,
        IAgentAuthority authority, IRepositoryPreparationAuthority preparations, TimeProvider clock)
        : ICommandHandler<Command, RepositoryPreparationProgress>
    {
        public async Task<RepositoryPreparationProgress> Handle(Command command, CancellationToken ct)
        {
            var p = command.Agent;
            if (p.Kind != RepositoryPreparationWork.Kind || !p.MayUse(RepositoryPreparationWork.Tool)
                || p.RepositoryPreparationId is not { } preparationId || p.OperatorNodeId is not { } nodeId
                || p.WorkDeadline is not { } deadline || p.RootId != p.ItemId)
                return new("Refused", null);
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({p.RootId.ToString()}))", ct);
            var existing = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.RootWorkId == p.RootId, ct);
            if (existing is not null)
            {
                if (existing.ProfileId != RepositoryPreparationProtocol.Profile || existing.OwnerId != p.MemberId
                    || existing.RootGeneration != p.Generation || existing.TargetNodeId != nodeId) return new("Refused", null);
                return new(existing.EffectiveState(clock.GetUtcNow()).ToString(), existing.Id);
            }
            var live = (await authority.DeriveAsync(new(p.ItemId, p.Generation), ct)).Principal;
            if (live is not { Kind: RepositoryPreparationWork.Kind } || live.RepositoryPreparationId != preparationId
                || live.RootId != p.RootId || live.MemberId != p.MemberId || live.OperatorNodeId != nodeId
                || !live.MayUse(RepositoryPreparationWork.Tool)) return new("Refused", null);
            var plan = await db.RepositoryPreparations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == preparationId, ct);
            if (plan is null || !await leases.IsCurrentAsync(p.ItemId, p.Generation, ct)
                || await preparations.CurrentAsync(preparationId, p.RootId, p.MemberId, nodeId, plan.ProfileRevision,
                    plan.SpecificationDigest, ct) is not { } confirmed || confirmed.WorkNotAfter != deadline)
                return new("Refused", null);
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"execution-node:" + nodeId.ToString()}))", ct);
            var now = clock.GetUtcNow();
            var until = now.AddSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds);
            if (deadline < until) until = deadline;
            var execution = new NodeExecution
            {
                Id = Guid.NewGuid(), RootWorkId = p.RootId, RootGeneration = p.Generation, OwnerId = p.MemberId,
                TargetNodeId = nodeId, ExecutorNodeId = nodeId, ProfileId = RepositoryPreparationProtocol.Profile,
                EngineVersion = NodeExecutionProtocol.EngineVersion, ModelName = access.ModelName, CreatedAt = now, NotAfter = until,
                Instruction = confirmed.Question, SpecificationDigest = plan.SpecificationDigest
            };
            var busy = await db.Executions.AnyAsync(e => e.ExecutorNodeId == nodeId
                && ((e.State == ExecutionState.Queued && e.NotAfter > now) || e.State == ExecutionState.Claimed
                    || e.State == ExecutionState.Starting || e.State == ExecutionState.Running
                    || e.State == ExecutionState.Unknown && !e.ProcessStopped), ct);
            if (await access.EnrollmentAsync(nodeId, ct) is null || busy || until <= now) execution.Refuse(now);
            db.Executions.Add(execution);
            await db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);
            return new(execution.State.ToString(), execution.Id);
        }
    }
}
