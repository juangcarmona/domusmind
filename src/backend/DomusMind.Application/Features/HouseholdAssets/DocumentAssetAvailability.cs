using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.HouseholdAssets;

public sealed class DocumentAssetAvailability(IDomusMindDbContext db) : IDocumentAssetAvailability
{
    public Task<bool> IsActiveAsync(Guid familyId, Guid assetId, CancellationToken cancellationToken) =>
        db.Set<Asset>().AsNoTracking().AnyAsync(asset => asset.Id == AssetId.From(assetId)
            && asset.FamilyId == new DomusMind.Domain.Family.FamilyId(familyId) && !asset.IsArchived,
            cancellationToken);
}
