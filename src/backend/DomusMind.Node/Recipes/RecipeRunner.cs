using System.Text.Json;
using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Reporting;

namespace DomusMind.Node.Recipes;

/// <summary>
/// Runs a reviewed recipe through its two fixed units (BR-MAINTENANCE-RECIPES, ADR-0033). The recipe and its digest come from
/// the policy of this machine and must equal what is installed now. A run plans again first: it stops when there is more to
/// change than the manifest allows, and changes nothing when there is nothing to do. The program receives that plan and may
/// change only what it lists. The key is recorded before the change, so a repeated key never runs twice.
/// </summary>
public sealed class RecipeRunner(IUnitControl units, IIdempotencyStore store, ResultReporter reporter, TimeProvider clock,
    string recipes = RecipeRunner.DefaultRecipes, string reports = RecipeRunner.DefaultReports)
{
    public const string DefaultRecipes = "/etc/domusmind-recipes";
    public const string DefaultReports = "/var/lib/domusmind-recipes";

    public static string PlanUnit(string recipe) => $"domusmind-recipe-plan@{recipe}.service";

    public static string ApplyUnit(string recipe) => $"domusmind-recipe-apply@{recipe}.service";

    public static bool Handles(string capability) =>
        capability is NodeCatalogue.RecipeList or NodeCatalogue.RecipePlan or NodeCatalogue.RecipeApply;

    public async Task<NodeResult> RunAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken)
    {
        NodeResult Report(NodeResultStatus status, string? reason, Dictionary<string, string>? values = null, string? failure = null) =>
            reporter.Report(request, policy.Info, status, reason, values ?? [], request.CapabilityId, failure);

        var applies = request.CapabilityId == NodeCatalogue.RecipeApply;
        if (applies && store.Get(request.IdempotencyKey) is { } stored)
            return stored.Result ?? Report(NodeResultStatus.Unknown, "interrupted");

        var decision = PolicyGuard.Evaluate(request, policy.Policy);
        if (!decision.Allowed || PolicyResolver.Resolve(request, policy.Policy) is not { } entry)
            return Report(NodeResultStatus.Refused, RefusalReasonCodes.Code(decision.Reason ?? RefusalReason.NotListed));
        if (request.CapabilityId == NodeCatalogue.RecipeList)
            return Report(NodeResultStatus.Succeeded, null, new() { [RecipeProtocol.RecipesValue] = Describe(policy.Policy!) });

        var name = entry.Arguments![NodeCatalogue.RecipeArgument];
        var installed = InstalledRecipe.Load(recipes, name);
        if (installed is null || installed.Digest != entry.Arguments[NodeCatalogue.DigestArgument])
            return Report(NodeResultStatus.Refused, RefusalReasonCodes.RecipeChanged);

        var (plan, planFailure) = await ExecuteAsync(PlanUnit(name), name, "plan", cancellationToken);
        if (plan is null || plan.Items.Any(item => item.Result is not (RecipeItemResult.Change or RecipeItemResult.Kept)))
            return Report(NodeResultStatus.Failed, "plan_failed", failure: planFailure);
        var changes = plan.Items.Count(item => item.Result == RecipeItemResult.Change);
        if (!applies) return Report(NodeResultStatus.Succeeded, null, Values(plan));
        if (changes > installed.Manifest.MaximumChanges) return Report(NodeResultStatus.Failed, RecipeProtocol.OverLimit, Values(plan));
        if (changes == 0) return Report(NodeResultStatus.Succeeded, RecipeProtocol.NothingToDo, Values(plan));

        store.Begin(request.IdempotencyKey);
        var (done, failure) = await ExecuteAsync(ApplyUnit(name), name, "apply", cancellationToken);
        var result = done is null || done.Items.Any(item => item.Result == RecipeItemResult.Change)
            ? Report(NodeResultStatus.Unknown, "outcome_unknown", failure: failure)
            : done.Items.Any(item => item.Result == RecipeItemResult.Failed)
                ? Report(NodeResultStatus.Failed, "some_failed", Values(done))
                : Report(NodeResultStatus.Succeeded, null, Values(done));
        store.Complete(request.IdempotencyKey, result);
        return result;
    }

    private string Describe(NodePolicy policy) => JsonSerializer.Serialize(
        InstalledRecipe.Names(recipes).Select(name => InstalledRecipe.Load(recipes, name)).OfType<InstalledRecipe>()
            .Select(recipe => new RecipeDescription(recipe.Folder, recipe.Manifest.Name, recipe.Manifest.Version, recipe.Manifest.Title,
                recipe.Manifest.Notes, recipe.Digest,
                recipe.Manifest.MaximumChanges, Allows(policy.Readings, NodeCatalogue.RecipePlan, recipe)
                    && Allows(policy.Actions, NodeCatalogue.RecipeApply, recipe))).ToList(),
        NodeProtocolJson.Default.ListRecipeDescription);

    private static bool Allows(List<PolicyEntry> entries, string capability, InstalledRecipe recipe) => entries.Any(entry =>
        entry.Id == capability && entry.Arguments?.GetValueOrDefault(NodeCatalogue.RecipeArgument) == recipe.Folder
        && entry.Arguments.GetValueOrDefault(NodeCatalogue.DigestArgument) == recipe.Digest);

    /// <summary>Starts the unit, waits for it to end and reads the report that this start wrote. An older report is no answer.</summary>
    private async Task<(RecipeReport? Report, string? Failure)> ExecuteAsync(string unit, string name, string operation, CancellationToken cancellationToken)
    {
        var started = clock.GetUtcNow();
        try
        {
            if (!await units.RunAsync(unit, RecipeProtocol.MaximumRun + TimeSpan.FromMinutes(1), cancellationToken)) return (null, "UnitFailed");
            var file = new FileInfo(Path.Combine(reports, name, operation + ".json"));
            if (!file.Exists || file.LinkTarget is not null || file.Length > RecipeProtocol.MaximumReportBytes
                || file.LastWriteTimeUtc < started.UtcDateTime.AddSeconds(-1)) return (null, "NoReport");
            return RecipeProtocol.ParseReport(await File.ReadAllTextAsync(file.FullName, cancellationToken)) is { } report
                ? (report, null) : (null, "InvalidReport");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, ex.GetType().Name);
        }
    }

    private static Dictionary<string, string> Values(RecipeReport report) =>
        new() { [RecipeProtocol.ReportValue] = JsonSerializer.Serialize(report, NodeProtocolJson.Default.RecipeReport) };
}
