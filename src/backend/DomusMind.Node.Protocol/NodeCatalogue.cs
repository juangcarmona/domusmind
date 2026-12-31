namespace DomusMind.Node.Protocol;

/// <summary>
/// The closed catalogue of what a node can do (ADR-0019, ADR-0033). Readings observe; an action restarts a unit or applies a reviewed recipe.
/// Nothing outside this list exists for the node, whatever a request or a policy says.
/// </summary>
public static class NodeCatalogue
{
    public const string ServiceState = "service-state";
    public const string Uptime = "uptime";
    public const string Disk = "disk";
    public const string Memory = "memory";
    public const string Load = "load";
    public const string RestartService = "restart-service";

    /// <summary>Says which recipes the machine holds, with their digest. Changes nothing.</summary>
    public const string RecipeList = "recipe-list";

    /// <summary>Asks a recipe what it would change and keep. Changes nothing.</summary>
    public const string RecipePlan = "recipe-plan";

    public const string RecipeApply = "recipe-apply";

    /// <summary>Argument name that carries a systemd unit.</summary>
    public const string UnitArgument = "unit";

    /// <summary>Argument name that carries a mount point.</summary>
    public const string MountArgument = "mount";

    public const string RecipeArgument = "recipe";

    /// <summary>Argument name that carries the SHA-256 of the installed recipe.</summary>
    public const string DigestArgument = "digest";

    public static IReadOnlyList<string> Readings { get; } = [ServiceState, Uptime, Disk, Memory, Load, RecipeList, RecipePlan];

    public static IReadOnlyList<string> Actions { get; } = [RestartService, RecipeApply];

    public static bool IsReading(string id) => Readings.Contains(id, StringComparer.Ordinal);

    public static bool IsAction(string id) => Actions.Contains(id, StringComparer.Ordinal);

    /// <summary>The argument names a catalogue entry accepts. Any other name is an extra field.</summary>
    public static IReadOnlyList<string> ArgumentNames(string id) => id switch
    {
        ServiceState or RestartService => [UnitArgument],
        Disk => [MountArgument],
        RecipePlan or RecipeApply => [RecipeArgument, DigestArgument],
        _ => []
    };
}
