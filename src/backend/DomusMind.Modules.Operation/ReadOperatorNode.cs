using System.Security.Claims;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>Queues one bounded reading batch per live operator work item, then returns only that batch's evidence.</summary>
internal static class ReadOperatorNode
{
    public const string Path = "/api/agent/operation/diagnosis";
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost(Path, async (
        ClaimsPrincipal user, IAgentAuthority authority, IWorkLeases leases, ICommandDispatcher commands, CancellationToken ct) =>
    {
        var subject = AgentWorkAccess.SubjectOf(user);
        var before = await authority.DeriveAsync(subject, ct);
        if (before.Principal is not { Kind: OperatorNodeWork.Kind, OperatorNodeId: not null } principal
            || !principal.MayUse(OperatorNodeWork.ReadTool)) return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)) return Results.Conflict();
        var result = await commands.Dispatch(new Command(principal), ct);
        var after = await authority.DeriveAsync(subject, ct);
        return after.Principal is not null && await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct)
            ? Results.Ok(result) : Results.Conflict();
    }).RequireAuthorization(AgentWorkAccess.Policy).WithTags("OperationAgent")
        .WithMetadata(new AgentToolRequirement(OperatorNodeWork.ReadTool))
        .Produces<NodeDiagnosisResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(AgentPrincipal Agent) : ICommand<NodeDiagnosisResponse>;

    internal sealed class Handler(OperationDbContext db, OperatorNodeReadAccess access, IWorkLeases leases,
        TimeProvider clock, IOptions<OperationOptions> options) : ICommandHandler<Command, NodeDiagnosisResponse>
    {
        public async Task<NodeDiagnosisResponse> Handle(Command command, CancellationToken ct)
        {
            var p = command.Agent;
            if (p.Kind != OperatorNodeWork.Kind || p.OperatorNodeId is not { } nodeId || !p.MayUse(OperatorNodeWork.ReadTool)
                || !await leases.IsCurrentAsync(p.ItemId, p.Generation, ct) || !await access.CanReadAsync(nodeId, ct))
                return new("Refused", null, []);
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
            // Serialize repeat calls on this work item; the existing unique idempotency index remains the final guard.
            if (db.Database.IsRelational())
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({p.ItemId.ToString()}))", ct);
            var owner = OperatorReadOrigin.For(p);
            var requests = await db.Requests.Where(q => q.NodeId == nodeId && q.RequestedBy == owner).ToListAsync(ct);
            foreach (var capability in OperatorNodeWork.Readings.Where(c => requests.All(q => q.CapabilityId != c)))
            {
                var request = new NodeWorkRequest { Id = Guid.NewGuid(), NodeId = nodeId, CapabilityId = capability,
                    RequestedBy = owner, IdempotencyKey = $"{p.ItemId:N}:{capability}", State = RequestState.Queued, CreatedAt = clock.GetUtcNow() };
                db.Requests.Add(request);
                requests.Add(request);
            }
            await db.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);
            var ids = requests.Select(q => q.Id).ToArray();
            var observations = await db.Observations.AsNoTracking().Where(o => ids.Contains(o.RequestId)).ToListAsync(ct);
            var now = clock.GetUtcNow();
            var readings = OperatorNodeWork.Readings.Select(capability =>
            {
                var observed = observations.FirstOrDefault(o => o.CapabilityId == capability);
                if (observed is null) return new NodeDiagnosisReading(capability, "Pending", null, new Dictionary<string, string>(), null, null, null);
                var age = Math.Max(0, (long)(now - observed.ReceivedAt).TotalSeconds);
                var stale = now - observed.ReceivedAt > options.Value.FreshnessWindow;
                return new NodeDiagnosisReading(capability, stale ? "Stale" : observed.Status, observed.ReasonCode,
                    stale ? new Dictionary<string, string>() : JsonSerializer.Deserialize<Dictionary<string, string>>(observed.ValueJson) ?? [],
                    observed.Source, observed.ObservedAt, age);
            }).ToArray();
            if (!await leases.IsCurrentAsync(p.ItemId, p.Generation, ct) || !await access.CanReadAsync(nodeId, ct)) return new("Refused", null, []);
            var name = await db.Nodes.AsNoTracking().Where(n => n.Id == nodeId).Select(n => n.Name).SingleAsync(ct);
            return new(readings.Any(o => o.Status == "Pending") ? "Pending" : "Complete", name, readings);
        }
    }
}
