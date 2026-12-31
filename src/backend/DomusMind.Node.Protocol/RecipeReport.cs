using System.Text.Json;
using System.Text.Json.Serialization;

namespace DomusMind.Node.Protocol;

[JsonConverter(typeof(JsonStringEnumConverter<RecipeItemResult>))]
public enum RecipeItemResult
{
    /// <summary>The plan would change it.</summary>
    Change,
    Changed,
    Kept,
    Failed
}

/// <summary>One thing a recipe looked at, and why it changes or stays.</summary>
public sealed record RecipeItem(string Name, RecipeItemResult Result, string Reason);

/// <summary>What a recipe prints as JSON, for its plan and for its run.</summary>
public sealed record RecipeReport(List<RecipeItem> Items);

/// <summary>What the machine says about one installed recipe. The folder is what a request names, so two versions can be installed at once. <see cref="Allowed"/> is true when its own policy lets this digest run.</summary>
public sealed record RecipeDescription(string Folder, string Name, string Version, string Title, string? Notes, string Digest, int MaximumChanges, bool Allowed);

/// <summary>The limits and names both ends of the wire share (BR-MAINTENANCE-RECIPES).</summary>
public static class RecipeProtocol
{
    public const string ReportValue = "report";
    public const string RecipesValue = "recipes";
    public const int MaximumReportBytes = 64 * 1024;
    public const int MaximumItems = 500;
    public const int MaximumText = 300;
    public const int MaximumRecipes = 32;
    public const string OverLimit = "over_limit";
    public const string NothingToDo = "nothing_to_do";

    /// <summary>A recipe runs for at most this long; the plan has the same limit. The service manager enforces it.</summary>
    public static TimeSpan MaximumRun { get; } = TimeSpan.FromMinutes(15);

    public static bool IsValidName(string? name) =>
        name is { Length: > 0 and <= 40 } && char.IsAsciiLetterLower(name[0])
        && name.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');

    public static bool IsValidDigest(string? digest) => digest is { Length: 64 } && digest.All(char.IsAsciiHexDigitLower);

    public static RecipeReport? ParseReport(string? json)
    {
        if (json is null || System.Text.Encoding.UTF8.GetByteCount(json) > MaximumReportBytes) return null;
        try
        {
            var report = JsonSerializer.Deserialize(json, NodeProtocolJson.Default.RecipeReport);
            return report?.Items is { Count: <= MaximumItems } items && items.All(IsValid) ? report : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static List<RecipeDescription>? ParseRecipes(string? json)
    {
        try
        {
            var recipes = json is null ? null : JsonSerializer.Deserialize(json, NodeProtocolJson.Default.ListRecipeDescription);
            return recipes is { Count: <= MaximumRecipes } && recipes.All(IsValid) ? recipes : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsValid(RecipeItem? item) => item is not null && IsText(item.Name) && IsText(item.Reason);

    private static bool IsValid(RecipeDescription? recipe) => recipe is not null && IsValidName(recipe.Folder) && IsValidName(recipe.Name)
        && IsValidDigest(recipe.Digest) && IsText(recipe.Version) && IsText(recipe.Title) && (recipe.Notes is null || IsText(recipe.Notes)) && recipe.MaximumChanges > 0;

    private static bool IsText(string? text) => text is { Length: > 0 and <= MaximumText } && !text.Any(char.IsControl);
}
