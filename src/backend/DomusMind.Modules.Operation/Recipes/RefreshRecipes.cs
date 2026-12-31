using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>Asks a machine which recipes it has. The answer arrives with its next call.</summary>
internal static class RefreshRecipes
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/nodes/{nodeId:guid}/recipes/refresh", (Guid nodeId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(nodeId), cancellationToken);
                return Results.Accepted();
            })).Produces(StatusCodes.Status202Accepted);

    internal sealed record Command(Guid NodeId) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            await RecipeAuthority.QueueAsync(db, command.NodeId, NodeCatalogue.RecipeList, "{}", null, time.GetUtcNow(), cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
