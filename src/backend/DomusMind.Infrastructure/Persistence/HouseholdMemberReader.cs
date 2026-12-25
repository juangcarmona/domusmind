using DomusMind.Domain.Family;
using DomusMind.Modules.Responsibilities;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Family-owned member data for Responsibilities, read without tracking.</summary>
public sealed class HouseholdMemberReader(DomusMindDbContext db) : IHouseholdMemberReader
{
    public async Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var family = await db.Set<Domain.Family.Family>().AsNoTracking().Include(f => f.Members)
            .SingleOrDefaultAsync(f => f.Id == FamilyId.From(familyId), cancellationToken);
        return family?.Members.Select(m => new HouseholdMember(m.Id.Value, m.Name.Value)).ToList();
    }
}
