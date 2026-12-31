using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Operation.Recipes;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>
/// A node claims its queued requests (plain poll). Expired leases are swept first. A request is handed out only if its grant
/// is still usable at this moment: a revoked or no longer reviewed request is cancelled instead (revocation before claim).
/// A disabled node gets nothing.
/// </summary>
internal static class ClaimRequests
{
    public static void MapEndpoint(RouteGroupBuilder nodeGroup) =>
        nodeGroup.MapPost(NodeRoutes.Claim, (HttpContext context, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                var response = await dispatcher.Dispatch(new Command(OperationHttp.NodeId(context)), cancellationToken);
                return Results.Text(
                    JsonSerializer.Serialize(response.Requests.ToArray(), NodeProtocolJson.Default.NodeRequestArray), "application/json");
            }));

    private const int BatchSize = 20;

    internal sealed record Command(Guid NodeId) : ICommand<Response>;

    internal sealed record Response(IReadOnlyList<NodeRequest> Requests);

    internal sealed class Handler(OperationDbContext db, TimeProvider time, IOptions<OperationOptions> options, IAgentAuthority? authority = null)
        : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var now = time.GetUtcNow();
            var node = await db.Nodes.SingleOrDefaultAsync(n => n.Id == command.NodeId, cancellationToken);
            if (node is null || node.State != NodeState.Enabled)
            {
                return new Response([]);
            }

            await LeaseExpiry.SweepAsync(db, now, cancellationToken);
            node.LastSeenAt = now;

            var queued = await db.Requests
                .Where(r => r.NodeId == node.Id && r.State == RequestState.Queued)
                .OrderBy(r => r.CreatedAt)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);
            var capabilities = await db.Capabilities.ToDictionaryAsync(c => c.Id, cancellationToken);
            var grants = await db.Grants.Where(g => g.NodeId == node.Id).ToDictionaryAsync(g => g.CapabilityId, cancellationToken);

            var handedOut = new List<NodeRequest>();
            foreach (var request in queued)
            {
                if (await OperatorReadOrigin.IsCurrentAsync(request.RequestedBy, node.Id, authority, cancellationToken)
                    && await RecipeAuthority.MayStartAsync(db, request, cancellationToken)
                    && capabilities.TryGetValue(request.CapabilityId, out var capability)
                    && capability.Kind is CapabilityKind.Reading or CapabilityKind.Action
                    && grants.TryGetValue(request.CapabilityId, out var grant)
                    && grant.IsUsableFor(capability))
                {
                    request.State = RequestState.Claimed;
                    request.ClaimedAt = now;
                    request.LeaseUntil = now + (RecipeAuthority.IsRecipe(request.CapabilityId) ? RecipeAuthority.Lease : options.Value.LeaseDuration);
                    handedOut.Add(new NodeRequest(
                        request.Id.ToString(),
                        request.IdempotencyKey,
                        request.CapabilityId,
                        JsonSerializer.Deserialize<Dictionary<string, string>>(request.ParametersJson) ?? []));
                }
                else
                {
                    request.State = RequestState.Cancelled;
                    request.Outcome = "GrantNotUsable";
                    request.CompletedAt = now;
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            return new Response(handedOut);
        }
    }
}
