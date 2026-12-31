using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>The operator withdraws an approval, which ends it for good, or starts again one that stopped with all the agents.</summary>
internal static class ChangeRecipeApproval
{
    public static void MapEndpoints(RouteGroupBuilder operatorGroup)
    {
        operatorGroup.MapDelete("/recipes/approvals/{approvalId:guid}", (Guid approvalId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            Run(dispatcher, new Command(approvalId, Withdraw: true), cancellationToken)).Produces(StatusCodes.Status204NoContent);
        operatorGroup.MapPost("/recipes/approvals/{approvalId:guid}/start", (Guid approvalId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            Run(dispatcher, new Command(approvalId, Withdraw: false), cancellationToken)).Produces(StatusCodes.Status204NoContent);
    }

    private static Task<IResult> Run(ICommandDispatcher dispatcher, Command command, CancellationToken cancellationToken) => OperationHttp.Run(async () =>
    {
        await dispatcher.Dispatch(command, cancellationToken);
        return Results.NoContent();
    }, OperationCodes.RecipeBusy);

    internal sealed record Command(Guid ApprovalId, bool Withdraw) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var approval = await db.RecipeApprovals.SingleOrDefaultAsync(a => a.Id == command.ApprovalId, cancellationToken)
                ?? throw new OperationException(OperationCodes.RecipeNotFound);
            if (approval.EndedAt is not null) return command.Withdraw ? Done.Instance : throw new OperationException(OperationCodes.RecipeNotApproved);
            var now = time.GetUtcNow();
            if (command.Withdraw) approval.EndedAt = now;
            else approval.StoppedAt = null;
            approval.Schedule(now);
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
