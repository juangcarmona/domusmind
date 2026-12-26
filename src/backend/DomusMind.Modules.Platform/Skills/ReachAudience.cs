namespace DomusMind.Modules.Platform.Skills;

/// <summary>
/// Who may decide a waiting version. A household manager may when the verifier's reach shows only the family is affected; a change
/// to a tool, a grant, a limit, the cases, the verifier or the policy, or text that shares, sends, tells, handles files, overrides earlier text or is not recognisably wording, is platform business and needs the operator (BR-SKILL-ACTIVATION).
/// The core maps the reach codes to an audience; the host cannot name the audience but chooses the codes, and a notice with no codes is family business (gap G12).
/// </summary>
internal static class ReachAudience
{
    public const string Family = "family";
    public const string Operator = "operator";

    private static readonly HashSet<string> OperatorOnly =
        [
            "tool_change", "instruction_order_changed", "topic:grant", "topic:limit", "topic:cases", "topic:verifier", "topic:policy",
            // Topics that move information or behaviour across the family boundary, and any change the verifier could not recognise as wording.
            "topic:share", "topic:send", "topic:tell", "topic:files", "topic:override", "topic:not wording"
        ];

    public static string Of(IEnumerable<string> reasons) => reasons.Any(OperatorOnly.Contains) ? Operator : Family;
}
