using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Disables a node. It takes effect before the next claim: the certificate is refused and its queued requests stay unclaimed.</summary>
internal static class DisableNode
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/nodes/{nodeId:guid}/disable", (Guid nodeId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(nodeId), cancellationToken);
                return Results.NoContent();
            }));

    internal sealed record Command(Guid NodeId) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var node = await db.Nodes.SingleOrDefaultAsync(n => n.Id == command.NodeId, cancellationToken)
                ?? throw new OperationException(OperationCodes.NodeNotFound);
            node.State = NodeState.Disabled;
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
