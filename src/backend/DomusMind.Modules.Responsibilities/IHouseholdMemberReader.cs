namespace DomusMind.Modules.Responsibilities;

/// <summary>Reads household members owned by Family; implemented by the host.</summary>
public interface IHouseholdMemberReader
{
    /// <summary>Returns the members of the household, or null when the household does not exist.</summary>
    Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken);
}

public sealed record HouseholdMember(Guid Id, string Name);
