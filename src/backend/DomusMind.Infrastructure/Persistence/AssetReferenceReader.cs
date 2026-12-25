using DomusMind.Domain.Family;
using DomusMind.Modules.HouseholdAssets;
using DomusMind.Modules.Responsibilities.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

public sealed class AssetReferenceReader(DomusMindDbContext db, IResponsibilityAreaReader areas) : IAssetReferenceReader
{
    public Task<bool> AreaExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken)
        => areas.ExistsAsync(familyId, areaId, cancellationToken);

    public Task<bool> MemberExistsAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken)
        => db.Set<Domain.Family.Family>().AsNoTracking().AnyAsync(
            family => family.Id == FamilyId.From(familyId)
                && family.Members.Any(member => member.Id == MemberId.From(memberId)), cancellationToken);
}
