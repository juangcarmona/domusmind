using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Node.Protocol;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>The maintenance of every machine for the operator: installed recipes, approvals and the last runs, without their lists.</summary>
internal static class ListRecipes
{
    private const int LastRuns = 30;

    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapGet("/recipes", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            Results.Ok(await dispatcher.Dispatch(new Query(), cancellationToken))).Produces<IReadOnlyList<RecipeNodeModel>>();

    internal sealed record Query : IQuery<IReadOnlyList<RecipeNodeModel>>;

    internal sealed record RecipeNodeModel(Guid NodeId, string Name, string State, DateTimeOffset? LastSeenAt, bool Granted, bool Asked, DateTimeOffset? ListedAt,
        IReadOnlyList<RecipeModel> Recipes, IReadOnlyList<RecipeApprovalModel> Approvals, IReadOnlyList<RecipeRunModel> Runs);

    internal sealed record RecipeModel(string Folder, string Name, string Version, string Title, string? Notes, int MaximumChanges, bool Allowed);

    internal sealed record RecipeApprovalModel(Guid Id, string Folder, string Name, string Version, string Title, int MaximumChanges, bool Current, string? RunAt,
        string? TimeZoneId, DateTimeOffset? NextRunAt, DateTimeOffset ApprovedAt, bool Stopped);

    internal sealed class Handler(OperationDbContext db) : IQueryHandler<Query, IReadOnlyList<RecipeNodeModel>>
    {
        private static readonly string[] Needed = [NodeCatalogue.RecipeList, NodeCatalogue.RecipePlan, NodeCatalogue.RecipeApply];

        public async Task<IReadOnlyList<RecipeNodeModel>> Handle(Query query, CancellationToken cancellationToken)
        {
            var capabilities = await db.Capabilities.AsNoTracking().Where(c => Needed.Contains(c.Id)).ToListAsync(cancellationToken);
            var models = new List<RecipeNodeModel>();
            foreach (var node in await db.Nodes.AsNoTracking().OrderBy(n => n.Name).ToListAsync(cancellationToken))
            {
                var grants = await db.Grants.AsNoTracking().Where(g => g.NodeId == node.Id).ToListAsync(cancellationToken);
                var (recipes, listedAt) = await RecipeAuthority.InstalledAsync(db, node.Id, cancellationToken);
                var approvals = await db.RecipeApprovals.AsNoTracking().Where(a => a.NodeId == node.Id && a.EndedAt == null).OrderBy(a => a.Title).ToListAsync(cancellationToken);
                var runs = await db.RecipeRuns.AsNoTracking().Where(r => r.NodeId == node.Id).OrderByDescending(r => r.CreatedAt).Take(LastRuns).ToListAsync(cancellationToken);
                var asked = await db.Requests.AnyAsync(r => r.NodeId == node.Id && r.CapabilityId == NodeCatalogue.RecipeList
                    && (r.State == RequestState.Queued || r.State == RequestState.Claimed), cancellationToken);
                models.Add(new(node.Id, node.Name, node.State.ToString(), node.LastSeenAt,
                    capabilities.Count == Needed.Length && capabilities.All(c => grants.Any(g => g.CapabilityId == c.Id && g.IsUsableFor(c))), asked, listedAt,
                    [.. recipes.Select(r => new RecipeModel(r.Folder, r.Name, r.Version, r.Title, r.Notes, r.MaximumChanges, r.Allowed))],
                    [.. approvals.Select(a => new RecipeApprovalModel(a.Id, a.Folder, a.Recipe, a.Version, a.Title, a.MaximumChanges,
                        recipes.Any(r => r.Folder == a.Folder && r.Digest == a.Digest && r.Allowed), a.RunAt?.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                        a.TimeZoneId, a.NextRunAt, a.ApprovedAt, a.StoppedAt is not null))],
                    [.. runs.Select(RecipeRunModel.Of)]));
            }

            return models;
        }
    }
}

/// <summary>One plan or run as the operator reads it. It has no outcome until the machine answers.</summary>
internal sealed record RecipeRunModel(Guid Id, Guid? ApprovalId, string Folder, bool Applies, bool Scheduled, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt,
    string? Outcome, string? Reason, int Changed, int Kept, int Failed)
{
    public static RecipeRunModel Of(RecipeRun run) => new(run.Id, run.ApprovalId, run.Folder, run.Applies, run.DueAt is not null, run.CreatedAt, run.CompletedAt,
        run.Outcome, run.Reason, run.Changed, run.Kept, run.Failed);
}
