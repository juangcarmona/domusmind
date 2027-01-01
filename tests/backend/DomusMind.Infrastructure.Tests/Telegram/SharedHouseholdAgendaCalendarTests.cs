using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class SharedHouseholdAgendaCalendarTests
{
    [Fact]
    public void Two_day_google_event_stays_busy_through_its_second_day()
    {
        var first = new DateOnly(2026, 3, 29);
        var entry = new ExternalCalendarEntryRecord(Guid.NewGuid(), Guid.NewGuid(), "Private title",
            first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            first.AddDays(2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            true, "confirmed", null, null, null, "Google");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");

        var row = SharedHouseholdAgendaProjection.CalendarRow(entry, "Member", details: false, zone);

        Assert.Equal("Ocupado", row.Title);
        Assert.Equal(first, row.Date);
        Assert.Equal(first.AddDays(1), row.EndDate);
        Assert.Null(row.Time);
        Assert.Null(row.EndTime);
    }

    [Fact]
    public async Task Telegram_projection_includes_google_entries_and_refresh_status()
    {
        var familyId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var household = new ProjectionHousehold(memberId);
        var calendars = new ProjectionCalendars();
        var pairing = new TelegramPairingRecord { FamilyId = familyId };
        var access = new AuthorizedTelegramRead(pairing, new TelegramReadGrantRecord(),
            new TelegramReadScope(["Agenda"], TimeZoneInfo.Utc), null);
        var question = new TelegramQuestion(null, new(2026, 12, 31), new(2026, 12, 31), false, true, null,
            PersonalCalendars: TelegramPersonalCalendars.BusyTime);

        await SharedHouseholdAgendaProjection.AddCalendarsAsync(household, calendars, access, question, [], CancellationToken.None);

        Assert.True(calendars.IncludeGoogleCalendarEntries);
        Assert.True(calendars.IncludeGoogleCalendarStatus);
    }

    private sealed class ProjectionHousehold(Guid memberId) : IHouseholdReader
    {
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>([new(memberId, "Member", "Member", null, "Adult", false)]);
        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid requestedMemberId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid requestedMemberId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid familyId, Guid requestedMemberId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class ProjectionCalendars : ICalendarExternalEntryReader
    {
        public bool IncludeGoogleCalendarEntries { get; private set; } = true;
        public bool IncludeGoogleCalendarStatus { get; private set; } = true;

        public Task<IReadOnlyList<ExternalCalendarEntryRecord>> GetEntriesAsync(IReadOnlyCollection<Guid> memberIds,
            DateOnly start, DateOnly endExclusive, CancellationToken cancellationToken, Guid? privateOwner = null,
            bool includeGoogleCalendarEntries = true)
        {
            IncludeGoogleCalendarEntries = includeGoogleCalendarEntries;
            return Task.FromResult<IReadOnlyList<ExternalCalendarEntryRecord>>([]);
        }

        public Task<IReadOnlyList<Guid>> GetMembersWithStoppedCalendarsAsync(IReadOnlyCollection<Guid> memberIds,
            CancellationToken cancellationToken, bool includeGoogleCalendarEntries = true, Guid? privateOwner = null)
        {
            IncludeGoogleCalendarStatus = includeGoogleCalendarEntries;
            return Task.FromResult<IReadOnlyList<Guid>>([]);
        }
    }
}
