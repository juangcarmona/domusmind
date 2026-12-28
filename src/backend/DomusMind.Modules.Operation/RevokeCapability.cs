using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Revokes a grant. It takes effect before the next claim: a queued request for it can no longer be claimed.</summary>
internal static class RevokeCapability
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapDelete(
            "/nodes/{nodeId:guid}/grants/{capabilityId}",
            (Guid nodeId, string capabilityId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(nodeId, capabilityId), cancellationToken);
                    return Results.NoContent();
                }));

    internal sealed record Command(Guid NodeId, string CapabilityId) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var grant = await db.Grants.SingleOrDefaultAsync(g => g.NodeId == command.NodeId && g.CapabilityId == command.CapabilityId, cancellationToken)
                ?? throw new OperationException(OperationCodes.GrantNotFound);
            grant.State = GrantState.Revoked;
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
