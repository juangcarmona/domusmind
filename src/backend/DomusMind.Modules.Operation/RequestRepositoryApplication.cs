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

internal static class RequestRepositoryApplication
{
    public const string Path = "/api/agent/operation/repository-application";
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost(Path, async (
        ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, ICommandDispatcher commands, CancellationToken ct) =>
    {
        var subject = AgentWorkAccess.SubjectOf(user); var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { Kind: RepositoryApplicationWork.Kind, RepositoryApplicationId: not null } principal
            || !principal.MayUse(RepositoryApplicationWork.Tool)) return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        var result = await commands.Dispatch(new Command(principal), ct);
        if ((await authority.DeriveAsync(subject, ct)).Principal is null || !await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        return Results.Ok(result);
    }).RequireAuthorization(AgentWorkAccess.Policy).WithTags("OperationAgent")
        .WithMetadata(new AgentToolRequirement(RepositoryApplicationWork.Tool)).Produces<RepositoryApplicationProgress>()
        .Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status409Conflict);
    internal sealed record Command(AgentPrincipal Agent) : ICommand<RepositoryApplicationProgress>;
    internal sealed class Handler(OperationDbContext db, OperatorApplicationAccess access, IWorkLeases leases,
        IAgentAuthority authority, IRepositoryApplicationAuthority applications, TimeProvider clock) : ICommandHandler<Command, RepositoryApplicationProgress>
    {
        public async Task<RepositoryApplicationProgress> Handle(Command command, CancellationToken ct)
        {
            var p = command.Agent;
            if (p.Kind != RepositoryApplicationWork.Kind || !p.MayUse(RepositoryApplicationWork.Tool) || p.RepositoryApplicationId is not { } id
                || p.OperatorNodeId is not { } nodeId || p.WorkDeadline is not { } deadline || p.RootId != p.ItemId) return new("Refused", null);
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({p.RootId.ToString()}))", ct);
            var existing = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.RootWorkId == p.RootId, ct);
            if (existing is not null) return existing.ProfileId == RepositoryApplicationProtocol.Profile && existing.OwnerId == p.MemberId
                && existing.RootGeneration == p.Generation && existing.TargetNodeId == nodeId
                    ? new(existing.EffectiveState(clock.GetUtcNow()).ToString(), existing.Id) : new("Refused", null);
            var plan = await db.RepositoryApplications.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            var live = (await authority.DeriveAsync(new(p.ItemId, p.Generation), ct)).Principal;
            if (plan is null || live is not { Kind: RepositoryApplicationWork.Kind } || live.RepositoryApplicationId != id
                || live.RootId != p.RootId || live.MemberId != p.MemberId || live.OperatorNodeId != nodeId || !live.MayUse(RepositoryApplicationWork.Tool)
                || !await leases.IsCurrentAsync(p.ItemId, p.Generation, ct)
                || await applications.CurrentAsync(id, p.RootId, p.MemberId, nodeId, plan.ProfileRevision, plan.SpecificationDigest, ct) is not { } confirmed
                || confirmed.WorkNotAfter != deadline) return new("Refused", null);
            if (tx is not null) await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({"execution-node:" + nodeId.ToString()}))", ct);
            var now = clock.GetUtcNow(); var until = now.AddSeconds(RepositoryApplicationProtocol.DeliverySeconds);
            if (deadline < until) until = deadline;
            var execution = new NodeExecution { Id = Guid.NewGuid(), RootWorkId = p.RootId, RootGeneration = p.Generation, OwnerId = p.MemberId,
                TargetNodeId = nodeId, ExecutorNodeId = nodeId, ProfileId = RepositoryApplicationProtocol.Profile,
                EngineVersion = RepositoryApplicationProtocol.Operation, ModelName = "", CreatedAt = now, NotAfter = until,
                Instruction = RepositoryApplicationProtocol.Operation, SpecificationDigest = plan.SpecificationDigest };
            var busy = await db.Executions.AnyAsync(e => e.ExecutorNodeId == nodeId && (e.State == ExecutionState.Queued && e.NotAfter > now
                || e.State == ExecutionState.Claimed || e.State == ExecutionState.Starting || e.State == ExecutionState.Running
                || e.State == ExecutionState.Unknown && !e.ProcessStopped), ct);
            if (await access.EnrollmentAsync(nodeId, ct, requireFresh: false) is null || busy || until <= now) execution.Refuse(now);
            db.Executions.Add(execution); await db.SaveChangesAsync(ct); if (tx is not null) await tx.CommitAsync(ct);
            return new(execution.State.ToString(), execution.Id);
        }
    }
}
