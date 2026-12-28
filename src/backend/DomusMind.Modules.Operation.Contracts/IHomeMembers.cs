namespace DomusMind.Modules.Operation.Contracts;

/// <summary>A household member who is linked to an account, as the household sees them. <see cref="IsAdult"/> comes from the member's role.</summary>
public sealed record HomeMember(Guid MemberId, bool IsAdult, bool IsManager);

/// <summary>
/// Family facts the Operation module needs and does not own (ADR-0023 decision 3). The core implements it from the household;
/// the module never reads family tables. A null answer means the account is not a linked member of that household.
/// </summary>
public interface IHomeMembers
{
    Task<HomeMember?> FindLinkedAsync(Guid familyId, Guid userId, CancellationToken cancellationToken);
}
