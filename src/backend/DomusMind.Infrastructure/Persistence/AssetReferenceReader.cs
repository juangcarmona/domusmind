using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.HouseholdAssets;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

public sealed class AssetReferenceReader(DomusMindDbContext db) : IAssetReferenceReader
{
    public Task<bool> AreaExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken)
        => db.Set<ResponsibilityDomain>().AsNoTracking().AnyAsync(
            area => area.FamilyId == FamilyId.From(familyId) && area.Id == ResponsibilityDomainId.From(areaId),
            cancellationToken);

    public Task<bool> MemberExistsAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken)
        => db.Set<Domain.Family.Family>().AsNoTracking().AnyAsync(
            family => family.Id == FamilyId.From(familyId)
                && family.Members.Any(member => member.Id == MemberId.From(memberId)), cancellationToken);
}
