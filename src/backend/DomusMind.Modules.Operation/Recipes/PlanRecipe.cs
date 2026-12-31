using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Node.Protocol;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>Asks a machine what one installed recipe would change now. It changes nothing and needs no approval.</summary>
internal static class PlanRecipe
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/nodes/{nodeId:guid}/recipes/{folder}/plans",
            (Guid nodeId, string folder, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                OperationHttp.Run(async () => Results.Json(await dispatcher.Dispatch(new Command(nodeId, folder), cancellationToken),
                    statusCode: StatusCodes.Status202Accepted))).Produces<RecipeRunAccepted>(StatusCodes.Status202Accepted);

    internal sealed record Command(Guid NodeId, string Folder) : ICommand<RecipeRunAccepted>;

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, RecipeRunAccepted>
    {
        public async Task<RecipeRunAccepted> Handle(Command command, CancellationToken cancellationToken)
        {
            var recipe = (await RecipeAuthority.InstalledAsync(db, command.NodeId, cancellationToken)).Recipes.SingleOrDefault(r => r.Folder == command.Folder)
                ?? throw new OperationException(OperationCodes.RecipeNotFound);
            if (await db.RecipeRuns.AnyAsync(r => r.NodeId == command.NodeId && r.Folder == recipe.Folder && r.CompletedAt == null, cancellationToken))
                throw new OperationException(OperationCodes.RecipeBusy);
            var now = time.GetUtcNow();
            var request = await RecipeAuthority.QueueAsync(db, command.NodeId, NodeCatalogue.RecipePlan,
                RecipeAuthority.Arguments(recipe.Folder, recipe.Digest), null, now, cancellationToken);
            var run = new RecipeRun
            {
                Id = Guid.NewGuid(), NodeId = command.NodeId, Folder = recipe.Folder, Digest = recipe.Digest, RequestId = request.Id, CreatedAt = now,
            };
            db.RecipeRuns.Add(run);
            await db.SaveChangesAsync(cancellationToken);
            return new(run.Id);
        }
    }
}

internal sealed record RecipeRunAccepted(Guid RunId);
