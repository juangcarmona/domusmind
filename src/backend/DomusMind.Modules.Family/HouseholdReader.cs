using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

/// <summary>Family-owned household facts for other modules, read without tracking.</summary>
internal sealed class HouseholdReader(FamilyDbContext db) : IHouseholdReader, IHouseholdFileMembers, IRecoveryRoster
{
    public async Task<IReadOnlyList<HouseholdFileMember>> ListAsync(CancellationToken cancellationToken)
    {
        var members = await db.Set<FamilyAggregate>().AsNoTracking()
            .SelectMany(family => family.Members)
            .Select(member => new { member.Id, member.Name, member.PreferredName, member.Role })
            .ToListAsync(cancellationToken);
        return members.Where(member => !member.Role.Equals(MemberRole.Pet)).Select(member =>
            new HouseholdFileMember(member.Id.Value, member.PreferredName ?? member.Name.Value)).ToArray();
    }

    public async Task<bool> IsOnlyHouseholdAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var id = FamilyId.From(familyId);
        return !await db.Set<FamilyAggregate>().AsNoTracking()
            .AnyAsync(family => family.Id != id, cancellationToken);
    }

    public async Task<IReadOnlyList<HouseholdMember>?> LockMembersAsync(Guid familyId,
        System.Data.Common.DbTransaction transaction, CancellationToken cancellationToken)
    {
        db.Database.SetDbConnection(transaction.Connection!, contextOwnsConnection: false);
        await db.Database.UseTransactionAsync(transaction, cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT id FROM family.family_members WHERE family_id = {familyId} ORDER BY id FOR UPDATE", cancellationToken);
        return await GetMembersAsync(familyId, cancellationToken);
    }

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
            .Select(f => new HouseholdSettings(f.TimeZoneId, f.FirstDayOfWeek, f.PrimaryLanguageCode, f.DateFormatPreference)
                { QuietHours = new QuietHours(f.QuietHoursStart, f.QuietHoursEnd) })
            .SingleOrDefaultAsync(cancellationToken);

    private static HouseholdMember Map(FamilyMember member) => new(member.Id.Value, member.Name.Value,
        member.DisplayName, member.AuthUserId, member.Role.Value, member.IsManager);
}
