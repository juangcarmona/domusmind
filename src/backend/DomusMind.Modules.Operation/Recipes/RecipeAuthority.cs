using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Recipes;

/// <summary>What lets a recipe start (BR-MAINTENANCE-RECIPES): a live approval of exactly this version, checked again when the machine takes the work.</summary>
internal static class RecipeAuthority
{
    private const string Origin = "recipe:";
    private const string Operator = "operator-recipes";

    /// <summary>A plan and a run have fifteen minutes each on the machine, and the answer has to arrive.</summary>
    public static TimeSpan Lease { get; } = 2 * RecipeProtocol.MaximumRun + TimeSpan.FromMinutes(5);

    public static bool IsRecipe(string capability) => capability is NodeCatalogue.RecipePlan or NodeCatalogue.RecipeApply;

    public static async Task<bool> MayStartAsync(OperationDbContext db, NodeWorkRequest request, CancellationToken cancellationToken)
    {
        if (request.CapabilityId != NodeCatalogue.RecipeApply) return true;
        if (!request.RequestedBy.StartsWith(Origin, StringComparison.Ordinal)
            || !Guid.TryParseExact(request.RequestedBy[Origin.Length..], "N", out var id)) return false;
        return await db.RecipeApprovals.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, cancellationToken) is { MayRun: true } approval
            && approval.NodeId == request.NodeId
            && JsonSerializer.Deserialize<Dictionary<string, string>>(request.ParametersJson) is { Count: 2 } arguments
            && arguments.GetValueOrDefault(NodeCatalogue.RecipeArgument) == approval.Folder
            && arguments.GetValueOrDefault(NodeCatalogue.DigestArgument) == approval.Digest;
    }

    /// <summary>Queues work for a machine that is enabled and holds the grant. The caller saves.</summary>
    public static async Task<NodeWorkRequest> QueueAsync(OperationDbContext db, Guid nodeId, string capabilityId, string parameters,
        Guid? approvalId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var node = await GrantCheck.EnabledNodeAsync(db, nodeId, cancellationToken);
        var capability = await GrantCheck.CapabilityAsync(db, capabilityId, cancellationToken);
        if (!await GrantCheck.IsUsableAsync(db, node.Id, capability, cancellationToken)) throw new OperationException(OperationCodes.GrantNotUsable);
        var request = new NodeWorkRequest
        {
            Id = Guid.NewGuid(), NodeId = node.Id, CapabilityId = capability.Id, ParametersJson = parameters,
            RequestedBy = approvalId is { } id ? Origin + id.ToString("N") : Operator, IdempotencyKey = Guid.NewGuid().ToString("N"),
            State = RequestState.Queued, CreatedAt = now,
        };
        db.Requests.Add(request);
        return request;
    }

    public static string Arguments(string folder, string digest) => ChangeText.Canonical(new Dictionary<string, string>
        { [NodeCatalogue.RecipeArgument] = folder, [NodeCatalogue.DigestArgument] = digest });

    /// <summary>The run of an approval. Two at once would judge the same things twice, so the second waits.</summary>
    public static async Task<RecipeRun> StartAsync(OperationDbContext db, RecipeApproval approval, DateTimeOffset? dueAt, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!approval.MayRun) throw new OperationException(OperationCodes.RecipeNotApproved);
        if (await db.RecipeRuns.AnyAsync(r => r.ApprovalId == approval.Id && r.CompletedAt == null, cancellationToken))
            throw new OperationException(OperationCodes.RecipeBusy);
        var request = await QueueAsync(db, approval.NodeId, NodeCatalogue.RecipeApply, Arguments(approval.Folder, approval.Digest), approval.Id, now, cancellationToken);
        var run = new RecipeRun
        {
            Id = Guid.NewGuid(), ApprovalId = approval.Id, NodeId = approval.NodeId, Folder = approval.Folder, Digest = approval.Digest,
            Applies = true, DueAt = dueAt, RequestId = request.Id, CreatedAt = now,
        };
        db.RecipeRuns.Add(run);
        return run;
    }

    /// <summary>The recipes that the machine said it has, and when.</summary>
    public static async Task<(List<RecipeDescription> Recipes, DateTimeOffset? At)> InstalledAsync(OperationDbContext db, Guid nodeId, CancellationToken cancellationToken)
    {
        var latest = await db.Observations.AsNoTracking()
            .Where(o => o.NodeId == nodeId && o.CapabilityId == NodeCatalogue.RecipeList && o.Status == RecipeOutcomes.Succeeded)
            .OrderByDescending(o => o.ReceivedAt).FirstOrDefaultAsync(cancellationToken);
        return (latest is null ? [] : RecipeProtocol.ParseRecipes(Value(latest, RecipeProtocol.RecipesValue)) ?? [], latest?.ReceivedAt);
    }

    public static async Task<RecipeReport?> ReportAsync(OperationDbContext db, Guid? requestId, CancellationToken cancellationToken) =>
        requestId is { } id && await db.Observations.AsNoTracking().SingleOrDefaultAsync(o => o.RequestId == id, cancellationToken) is { } observation
            ? RecipeProtocol.ParseReport(Value(observation, RecipeProtocol.ReportValue)) : null;

    private static string? Value(Observation observation, string name) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(observation.ValueJson)?.GetValueOrDefault(name);
}

internal sealed class ScheduledMaintenance(OperationDbContext db, TimeProvider time) : IScheduledMaintenance
{
    public async Task StopAsync(Guid familyId, CancellationToken cancellationToken)
    {
        foreach (var approval in await db.RecipeApprovals.Where(a => a.FamilyId == familyId && a.EndedAt == null && a.StoppedAt == null).ToListAsync(cancellationToken))
        {
            approval.StoppedAt = time.GetUtcNow();
            approval.NextRunAt = null;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
