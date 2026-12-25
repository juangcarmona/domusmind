using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Family-owned member data for Calendar, read without tracking.</summary>
public sealed class CalendarHouseholdReader(DomusMindDbContext db) : ICalendarHouseholdReader
{
    public async Task<IReadOnlyList<CalendarHouseholdMember>?> GetMembersAsync(Guid familyId,
        CancellationToken cancellationToken)
    {
        var family = await db.Set<Domain.Family.Family>().AsNoTracking().Include(f => f.Members)
            .SingleOrDefaultAsync(f => f.Id == FamilyId.From(familyId), cancellationToken);
        return family?.Members.Select(m => new CalendarHouseholdMember(m.Id.Value, m.Name.Value)).ToList();
    }

    public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var member = MemberId.From(memberId);
        return db.Set<Domain.Family.Family>().AsNoTracking()
            .AnyAsync(f => f.Id == family && f.Members.Any(m => m.Id == member), cancellationToken);
    }
}
