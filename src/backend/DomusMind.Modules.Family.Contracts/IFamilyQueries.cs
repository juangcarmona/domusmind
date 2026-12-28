using DomusMind.Contracts.Family;

namespace DomusMind.Modules.Family.Contracts;

/// <summary>
/// Authorized household reads for the host, MCP and assistant. Each call checks that
/// <c>requestedByUserId</c> may access the household and throws <see cref="FamilyException"/> otherwise.
/// </summary>
public interface IFamilyQueries
{
    Task<FamilyResponse> GetFamilyAsync(Guid familyId, Guid requestedByUserId, CancellationToken cancellationToken);

    Task<FamilyResponse> GetMyFamilyAsync(Guid requestedByUserId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<MemberDirectoryItemResponse>> GetMembersAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken);

    Task<HouseholdTimelineResponse> GetHouseholdTimelineAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken);
}
