namespace DomusMind.Modules.HouseholdAssets.Contracts;

public sealed record AssetOverview(Guid Id, string Name, string Category);

public interface IAssetReader
{
    Task<bool> IsActiveAsync(Guid familyId, Guid assetId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AssetOverview>> ListActiveAsync(Guid familyId, IReadOnlyCollection<Guid> resourceIds,
        bool allResources, bool propertiesOnly, int maxCount, CancellationToken cancellationToken);
}
