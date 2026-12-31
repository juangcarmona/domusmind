namespace DomusMind.Node.Policy;

/// <summary>The closed reason codes the node reports and counts for a refusal.</summary>
public static class RefusalReasonCodes
{
    /// <summary>The policy names a unit that is not a plain service name. Refused before any process starts.</summary>
    public const string InvalidUnit = "invalid_unit";

    /// <summary>The installed recipe is not the one that the policy names.</summary>
    public const string RecipeChanged = "recipe_changed";

    public static IReadOnlyList<string> All { get; } =
    [
        Code(RefusalReason.PolicyUnavailable),
        Code(RefusalReason.UnknownCapability),
        Code(RefusalReason.NotListed),
        Code(RefusalReason.ExtraArgument),
        Code(RefusalReason.ArgumentMismatch),
        InvalidUnit,
        RecipeChanged
    ];

    public static string Code(RefusalReason reason) => reason switch
    {
        RefusalReason.PolicyUnavailable => "policy_unavailable",
        RefusalReason.UnknownCapability => "unknown_capability",
        RefusalReason.NotListed => "not_listed",
        RefusalReason.ExtraArgument => "extra_argument",
        RefusalReason.ArgumentMismatch => "argument_mismatch",
        _ => "refused"
    };
}
