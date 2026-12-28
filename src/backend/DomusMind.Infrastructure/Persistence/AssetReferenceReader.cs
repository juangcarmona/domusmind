using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.HouseholdAssets;
using DomusMind.Modules.Responsibilities.Contracts;

namespace DomusMind.Infrastructure.Persistence;

public sealed class AssetReferenceReader(IHouseholdReader household, IResponsibilityAreaReader areas) : IAssetReferenceReader
{
    public Task<bool> AreaExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken)
        => areas.ExistsAsync(familyId, areaId, cancellationToken);

    public Task<bool> MemberExistsAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken)
        => household.HasMemberAsync(familyId, memberId, cancellationToken);
}
