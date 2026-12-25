using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

/// <summary>Family-owned household facts for other modules, read without tracking.</summary>
internal sealed class HouseholdReader(FamilyDbContext db) : IHouseholdReader
{
    public async Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var family = await db.Set<FamilyAggregate>().AsNoTracking().Include(f => f.Members)
            .SingleOrDefaultAsync(f => f.Id == FamilyId.From(familyId), cancellationToken);
        return family?.Members.Select(Map).ToList();
    }

    public async Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken)
    {
        var member = await db.Set<FamilyAggregate>().AsNoTracking().Where(f => f.Id == FamilyId.From(familyId))
            .SelectMany(f => f.Members).Where(m => m.Id == MemberId.From(memberId)).SingleOrDefaultAsync(cancellationToken);
        return member is null ? null : Map(member);
    }

    public async Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken)
    {
        var member = await db.Set<FamilyAggregate>().AsNoTracking().SelectMany(f => f.Members)
            .Where(m => m.Id == MemberId.From(memberId)).FirstOrDefaultAsync(cancellationToken);
        return member is null ? null : Map(member);
    }

    public async Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken)
    {
        var member = await db.Set<FamilyAggregate>().AsNoTracking().Where(f => f.Id == FamilyId.From(familyId))
            .SelectMany(f => f.Members).Where(m => m.AuthUserId == userId).SingleOrDefaultAsync(cancellationToken);
        return member is null ? null : Map(member);
    }

    public async Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken)
    {
        var member = await db.Set<FamilyAggregate>().AsNoTracking().SelectMany(f => f.Members)
            .Where(m => m.AuthUserId == userId).FirstOrDefaultAsync(cancellationToken);
        return member is null ? null : Map(member);
    }

    public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var member = MemberId.From(memberId);
        return db.Set<FamilyAggregate>().AsNoTracking()
            .AnyAsync(f => f.Id == family && f.Members.Any(m => m.Id == member), cancellationToken);
    }

    public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) =>
        db.Set<FamilyAggregate>().AsNoTracking().Where(f => f.Id == FamilyId.From(familyId))
            .Select(f => new HouseholdSettings(f.TimeZoneId, f.FirstDayOfWeek, f.PrimaryLanguageCode, f.DateFormatPreference))
            .SingleOrDefaultAsync(cancellationToken);

    private static HouseholdMember Map(FamilyMember member) => new(member.Id.Value, member.Name.Value,
        member.DisplayName, member.AuthUserId, member.Role.Value, member.IsManager);
}
