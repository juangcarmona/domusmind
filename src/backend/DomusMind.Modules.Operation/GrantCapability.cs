using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Records the operator's review of one capability for one node and grants it. The command carries the definition hash the
/// operator reviewed; a hash that is no longer current is refused, so a stale review never becomes a grant.
/// </summary>
internal static class GrantCapability
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPut(
            "/nodes/{nodeId:guid}/grants/{capabilityId}",
            (Guid nodeId, string capabilityId, GrantRequest body, System.Security.Claims.ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(
                        new Command(nodeId, capabilityId, body.ReviewedDefinitionHash, OperationHttp.Reviewer(user)), cancellationToken);
                    return Results.NoContent();
                }));

    internal sealed record GrantRequest(string ReviewedDefinitionHash);

    internal sealed record Command(Guid NodeId, string CapabilityId, string ReviewedDefinitionHash, string ReviewedBy) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!await db.Nodes.AnyAsync(n => n.Id == command.NodeId, cancellationToken))
            {
                throw new OperationException(OperationCodes.NodeNotFound);
            }

            var capability = await GrantCheck.CapabilityAsync(db, command.CapabilityId, cancellationToken);
            if (!string.Equals(command.ReviewedDefinitionHash, capability.DefinitionHash, StringComparison.Ordinal))
            {
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);
            }

            var grant = await db.Grants.SingleOrDefaultAsync(g => g.NodeId == command.NodeId && g.CapabilityId == capability.Id, cancellationToken);
            if (grant is null)
            {
                grant = new NodeGrant { Id = Guid.NewGuid(), NodeId = command.NodeId, CapabilityId = capability.Id };
                db.Grants.Add(grant);
            }

            grant.ReviewedDefinitionHash = capability.DefinitionHash;
            grant.ReviewedBy = command.ReviewedBy;
            grant.ReviewedAt = time.GetUtcNow();
            grant.State = GrantState.Granted;
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
