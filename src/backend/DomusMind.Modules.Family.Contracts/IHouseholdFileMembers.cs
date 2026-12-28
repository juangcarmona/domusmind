namespace DomusMind.Modules.Family.Contracts;

public sealed record HouseholdFileMember(Guid Id, string DisplayName);

/// <summary>Household identities and display names for reconciling personal storage directories.</summary>
public interface IHouseholdFileMembers
{
    Task<IReadOnlyList<HouseholdFileMember>> ListAsync(CancellationToken cancellationToken);
    Task<bool> IsOnlyHouseholdAsync(Guid familyId, CancellationToken cancellationToken);
}
