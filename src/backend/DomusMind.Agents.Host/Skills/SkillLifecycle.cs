namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// The only moves a stored version may make: PROPOSED to WAITING, ACTIVE or REJECTED; WAITING to ACTIVE or REJECTED; ACTIVE to
/// RETIRED; RETIRED to ACTIVE (rollback). REJECTED is final. The database trigger repeats this table.
/// </summary>
internal static class SkillLifecycle
{
    private static readonly HashSet<(string From, string To)> Moves =
    [
        (SkillStates.Proposed, SkillStates.Waiting),
        (SkillStates.Proposed, SkillStates.Active),
        (SkillStates.Proposed, SkillStates.Rejected),
        (SkillStates.Waiting, SkillStates.Active),
        (SkillStates.Waiting, SkillStates.Rejected),
        (SkillStates.Active, SkillStates.Retired),
        (SkillStates.Retired, SkillStates.Active),
    ];

    public static bool CanMove(string from, string to) => Moves.Contains((from, to));
}
