using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>The operator runs an approved recipe now. The approval covers it, so there is no other confirmation.</summary>
internal static class RunRecipe
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/recipes/approvals/{approvalId:guid}/runs", (Guid approvalId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () => Results.Json(await dispatcher.Dispatch(new Command(approvalId), cancellationToken),
                statusCode: StatusCodes.Status202Accepted))).Produces<RecipeRunAccepted>(StatusCodes.Status202Accepted);

    internal sealed record Command(Guid ApprovalId) : ICommand<RecipeRunAccepted>;

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, RecipeRunAccepted>
    {
        public async Task<RecipeRunAccepted> Handle(Command command, CancellationToken cancellationToken)
        {
            var approval = await db.RecipeApprovals.SingleOrDefaultAsync(a => a.Id == command.ApprovalId, cancellationToken)
                ?? throw new OperationException(OperationCodes.RecipeNotFound);
            var run = await RecipeAuthority.StartAsync(db, approval, null, time.GetUtcNow(), cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return new(run.Id);
        }
    }
}
