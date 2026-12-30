using DomusMind.Modules.Family.Contracts;
using System.Runtime.CompilerServices;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

/// <summary>Gives a test's in-memory context a companion Calendar context and a household stub, as production has separate modules.</summary>
internal static class TestCalendar
{
    private static readonly ConditionalWeakTable<DbContext, CalendarDbContext> Companions = new();
    private static readonly ConditionalWeakTable<DbContext, StubCalendarHouseholdReader> Households = new();

    /// <summary>The Calendar context of the test; a Calendar context is its own companion.</summary>
    public static CalendarDbContext For(DbContext any) => any as CalendarDbContext ?? Companions.GetValue(any, _ =>
        new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options));

    public static StubCalendarHouseholdReader Household(DbContext any) =>
        Households.GetValue(any, _ => new StubCalendarHouseholdReader());

    public static CalendarPlanReader Plans(DbContext any) => new(For(any));

    public static CalendarExternalEntryReader Entries(DbContext any) => new(For(any));

    public static void Add(DbContext any, params CalendarEvent[] plans)
    {
        var db = For(any);
        db.Set<CalendarEvent>().AddRange(plans);
        db.SaveChanges();
    }
}

/// <summary>Household facts for Calendar tests; seed with <see cref="Add"/>.</summary>
internal sealed class StubCalendarHouseholdReader : IHouseholdReader
{
    private readonly Dictionary<Guid, Domain.Family.Family> _families = [];

    /// <summary>A household where everybody belongs, for tests about something else.</summary>
    public static StubCalendarHouseholdReader Everyone { get; } = new() { _everyone = true };

    private bool _everyone;

    public void Add(Domain.Family.Family family) => _families[family.Id.Value] = family;

    public bool Contains(Guid familyId) => _families.ContainsKey(familyId);

    public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<HouseholdMember>?>(_families.TryGetValue(familyId, out var family)
            ? family.Members.Select(m => new HouseholdMember(m.Id.Value, m.Name.Value, m.DisplayName, m.AuthUserId, m.Role.Value, m.IsManager)).ToList()
            : null);

    public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) =>
        Task.FromResult(_everyone || _families.TryGetValue(familyId, out var family) && family.Members.Any(m => m.Id.Value == memberId));

    public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<HouseholdMember?>(_everyone ? new(userId, "Marta", "Marta", userId, "Adult", false) : null);
    public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) =>
        Task.FromResult(_families.TryGetValue(familyId, out var family) ? new HouseholdSettings(family.TimeZoneId, null, null, null) : null);
}

/// <summary>Permissive owner stub for existing connection mechanics tests; authorization is tested separately.</summary>
internal sealed class ConnectionOwnerTestReader(CalendarDbContext db) : IHouseholdReader
{
    public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct)
    {
        var connection = db.Set<DomusMind.Domain.Calendar.ExternalConnections.ExternalCalendarConnection>()
            .AsEnumerable().FirstOrDefault(c => c.FamilyId.Value == familyId);
        return Task.FromResult(connection is null ? null : new HouseholdMember(connection.MemberId.Value, "Test", "Test", userId, "adult", false));
    }
    public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) => throw new NotSupportedException();
    public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
    public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => Task.FromResult(
        db.Set<DomusMind.Domain.Calendar.ExternalConnections.ExternalCalendarConnection>().AsEnumerable()
            .Any(c => c.FamilyId.Value == familyId && c.MemberId.Value == memberId));
    public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
}
