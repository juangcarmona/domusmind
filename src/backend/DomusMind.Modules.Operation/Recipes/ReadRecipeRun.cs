using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>One plan or run with its list: what changed or would change, what stayed and why.</summary>
internal static class ReadRecipeRun
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapGet("/recipes/runs/{runId:guid}", (Guid runId, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () => Results.Ok(await dispatcher.Dispatch(new Query(runId), cancellationToken)))).Produces<RecipeRunDetailModel>();

    internal sealed record Query(Guid RunId) : IQuery<RecipeRunDetailModel>;

    internal sealed record RecipeRunDetailModel(RecipeRunModel Run, IReadOnlyList<RecipeRunItemModel> Items);

    internal sealed record RecipeRunItemModel(string Name, string Result, string Reason);

    internal sealed class Handler(OperationDbContext db) : IQueryHandler<Query, RecipeRunDetailModel>
    {
        public async Task<RecipeRunDetailModel> Handle(Query query, CancellationToken cancellationToken)
        {
            var run = await db.RecipeRuns.AsNoTracking().SingleOrDefaultAsync(r => r.Id == query.RunId, cancellationToken)
                ?? throw new OperationException(OperationCodes.RequestNotFound);
            var report = await RecipeAuthority.ReportAsync(db, run.RequestId, cancellationToken);
            return new(RecipeRunModel.Of(run), [.. (report?.Items ?? []).Select(i => new RecipeRunItemModel(i.Name, i.Result.ToString(), i.Reason))]);
        }
    }
}
