using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

internal sealed record GrantSummary(string CapabilityId, string State, bool Usable, string ReviewedBy, DateTimeOffset ReviewedAt);

internal sealed record ObservationSummary(
    string CapabilityId, string Status, string? ReasonCode, Dictionary<string, string> Values, string Source,
    DateTimeOffset ObservedAt, long AgeSeconds, string PolicyVersion, string PolicyHash);

/// <summary>One node as the operator sees it: configured facts (state, grants) and observed facts (observations) in separate fields.</summary>
internal sealed record NodeSummary(
    Guid Id, string Name, string State, string Freshness, DateTimeOffset? LastSeenAt, DateTimeOffset? LastObservedAt,
    IReadOnlyList<GrantSummary> Grants, IReadOnlyList<ObservationSummary> Observations);

/// <summary>
/// Lists nodes with the freshness label, grants and the latest observation per capability, each with source and age.
/// Age and freshness use the core clock (when the result arrived), never the node clock. Expired leases are swept first.
/// </summary>
internal static class ListNodes
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapGet("/nodes", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            Results.Ok(await dispatcher.Dispatch(new Query(), cancellationToken)));

    public static void MapAgentEndpoint(RouteGroupBuilder agentGroup) =>
        agentGroup.MapGet("/nodes", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            Results.Ok(await dispatcher.Dispatch(new Query(), cancellationToken)));

    internal sealed record Query : IQuery<Response>;

    internal sealed record Response(IReadOnlyList<NodeSummary> Nodes);

    internal sealed class Handler(OperationDbContext db, TimeProvider time, IOptions<OperationOptions> options)
        : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var now = time.GetUtcNow();
            await LeaseExpiry.SweepAsync(db, now, cancellationToken);

            var nodes = await db.Nodes.AsNoTracking().OrderBy(n => n.Name).ToListAsync(cancellationToken);
            var capabilities = await db.Capabilities.AsNoTracking().ToDictionaryAsync(c => c.Id, cancellationToken);
            var grants = await db.Grants.AsNoTracking().ToListAsync(cancellationToken);
            var verified = (await db.Observations.AsNoTracking()
                    .Where(o => o.Status == "Succeeded")
                    .GroupBy(o => o.NodeId)
                    .Select(g => new { NodeId = g.Key, ReceivedAt = g.Max(o => o.ReceivedAt) })
                    .ToListAsync(cancellationToken))
                .ToDictionary(x => x.NodeId, x => x.ReceivedAt);
            var latest = await db.Observations.AsNoTracking()
                .Where(o => o.CapabilityId != NodeCatalogue.RecipeList && o.CapabilityId != NodeCatalogue.RecipePlan && o.CapabilityId != NodeCatalogue.RecipeApply
                    && o.ReceivedAt == db.Observations
                    .Where(x => x.NodeId == o.NodeId && x.CapabilityId == o.CapabilityId)
                    .Max(x => x.ReceivedAt))
                .ToListAsync(cancellationToken);

            var summaries = nodes.Select(node =>
            {
                DateTimeOffset? lastObserved = verified.TryGetValue(node.Id, out var received) ? received : null;
                var label = Freshness.Of(node.LastSeenAt, lastObserved, now, options.Value.FreshnessWindow);
                return new NodeSummary(
                    node.Id, node.Name, node.State.ToString(), label.ToString(), node.LastSeenAt, lastObserved,
                    grants.Where(g => g.NodeId == node.Id).OrderBy(g => g.CapabilityId, StringComparer.Ordinal)
                        .Select(g => new GrantSummary(
                            g.CapabilityId, g.State.ToString(),
                            capabilities.TryGetValue(g.CapabilityId, out var c) && g.IsUsableFor(c),
                            g.ReviewedBy, g.ReviewedAt))
                        .ToList(),
                    latest.Where(o => o.NodeId == node.Id)
                        .GroupBy(o => o.CapabilityId).Select(g => g.First())
                        .OrderBy(o => o.CapabilityId, StringComparer.Ordinal)
                        .Select(o => new ObservationSummary(
                            o.CapabilityId, o.Status, o.ReasonCode,
                            JsonSerializer.Deserialize<Dictionary<string, string>>(o.ValueJson) ?? [],
                            o.Source, o.ObservedAt, (long)(now - o.ReceivedAt).TotalSeconds, o.PolicyVersion, o.PolicyHash))
                        .ToList());
            }).ToList();
            return new Response(summaries);
        }
    }
}
