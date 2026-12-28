using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Modules.HouseholdAssets.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.HouseholdAssets.Persistence;

public sealed class AssetReader(HouseholdAssetsDbContext db) : IAssetReader
{
    public Task<bool> IsActiveAsync(Guid familyId, Guid assetId, CancellationToken cancellationToken)
        => db.Set<Asset>().AsNoTracking().AnyAsync(asset => asset.Id == AssetId.From(assetId)
            && asset.FamilyId == FamilyId.From(familyId) && !asset.IsArchived, cancellationToken);

    public async Task<IReadOnlyList<AssetOverview>> ListActiveAsync(Guid familyId, IReadOnlyCollection<Guid> resourceIds,
        bool allResources, bool propertiesOnly, int maxCount, CancellationToken cancellationToken)
    {
        var ids = resourceIds.Select(AssetId.From).ToArray();
        return await db.Set<Asset>().AsNoTracking()
            .Where(asset => asset.FamilyId == FamilyId.From(familyId) && !asset.IsArchived
                && (allResources || ids.Contains(asset.Id))
                && (!propertiesOnly || asset.Category == "Property"))
            .OrderBy(asset => asset.Name).ThenBy(asset => asset.Id).Take(maxCount)
            .Select(asset => new AssetOverview(asset.Id.Value, asset.Name, asset.Category))
            .ToListAsync(cancellationToken);
    }
}
