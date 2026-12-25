namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// The only moves a stored version may make: PROPOSED to WAITING, ACTIVE or REJECTED; WAITING to ACTIVE or REJECTED; ACTIVE to
/// RETIRED; RETIRED to ACTIVE (rollback). REJECTED is final. The database trigger repeats this table.
/// </summary>
internal static class SkillLifecycle
{
    public static bool CanMove(string from, string to) => throw new NotImplementedException();
}
