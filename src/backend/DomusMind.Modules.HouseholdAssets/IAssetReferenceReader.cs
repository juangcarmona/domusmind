namespace DomusMind.Modules.HouseholdAssets;

public interface IAssetReferenceReader
{
    Task<bool> AreaExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken);
    Task<bool> MemberExistsAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken);
}
