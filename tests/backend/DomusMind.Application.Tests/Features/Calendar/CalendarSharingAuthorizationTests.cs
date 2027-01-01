using DomusMind.Application.Tests.Features.Lists;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class CalendarSharingAuthorizationTests
{
    [Fact]
    public async Task NewGoogleCalendarIsSharedByDefaultAndOwnerChoiceSurvivesReconfiguration()
    {
        var (db, family, member, connection, _, _, user) = await Seed(ExternalCalendarProvider.Google);
        var handler = new ConfigureExternalCalendarConnection.Handler(db, new StubCalendarEventLogWriter(),
            new StubCalendarAuthorizationService(), new SharingHousehold(family, member, user),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<ConfigureExternalCalendarConnection.Handler>.Instance);
        var command = new ConfigureExternalCalendarConnection.Command(family, member, connection,
            [("new-calendar", "New calendar", true, null)], 90, true, 60, user);
        await handler.Handle(command, default);
        var feed = await db.Set<ExternalCalendarFeed>().SingleAsync(feed => feed.ProviderCalendarId == "new-calendar");
        Assert.True(feed.ShareWithHousehold);
        feed.SetHouseholdVisibility(false, DateTime.UtcNow);
        await db.SaveChangesAsync();
        await handler.Handle(command, default);
        Assert.False(feed.ShareWithHousehold);
    }

    [Fact]
    public async Task OwnerCanSetFeedAndEventChoicesWithoutChangingProviderFields()
    {
        var (db, family, member, connection, feed, entry, user) = await Seed();
        var household = new SharingHousehold(family, member, user);
        var auth = new StubCalendarAuthorizationService();
        await new SetCalendarFeedSharing.Handler(db, auth, household).Handle(
            new(family, member, connection, feed, new("label", "Work"), user), CancellationToken.None);
        var day = DateOnly.FromDateTime(DateTime.UtcNow);
        var shared = await new CalendarExternalEntryReader(db).GetEntriesAsync([member], day, day.AddDays(1), CancellationToken.None);
        shared.Should().ContainSingle().Which.Title.Should().Be("Work");
        shared.Single().Location.Should().BeNull();
        var detail = await new GetExternalCalendarEntry.Handler(db, auth, household).Handle(
            new(family, member, entry, user), CancellationToken.None);
        detail.Title.Should().Be("Work");
        detail.Location.Should().BeNull();
        var agenda = await new GetMemberAgenda.Handler(db, household, auth, TestLists.Reader(db)).Handle(
            new(family, member, null, null, user), CancellationToken.None);
        var item = agenda.Items.Should().ContainSingle(x => x.Type == "external-calendar-entry").Subject;
        item.Title.Should().Be("Work");
        item.Location.Should().BeNull();
        item.ParticipantSummary.Should().BeNull();
        item.OpenInProviderUrl.Should().BeNull();
        await new SetCalendarEntrySharing.Handler(db, auth, household).Handle(
            new(family, member, connection, entry, new("full", null), user), CancellationToken.None);
        var storedFeed = await db.Set<ExternalCalendarFeed>().SingleAsync();
        var storedEntry = await db.Set<ExternalCalendarEntry>().SingleAsync();
        storedFeed.DefaultSharingLabel.Should().Be("Work");
        storedEntry.SharingOverrideMode.Should().Be("full");
        storedEntry.Title.Should().Be("Existing event");
        storedEntry.ExternalEventId.Should().Be("provider-id");
        shared = await new CalendarExternalEntryReader(db).GetEntriesAsync([member], day, day.AddDays(1), CancellationToken.None);
        shared.Should().ContainSingle().Which.Title.Should().Be("Existing event");
        var choices = await new GetCalendarEntrySharing.Handler(db, auth, household).Handle(
            new(family, member, entry, user), CancellationToken.None);
        choices.ConnectionId.Should().Be(connection);
        choices.Mode.Should().Be("full");
        await new SetCalendarEntrySharing.Handler(db, auth, household).Handle(
            new(family, member, connection, entry, new("inherit", null), user), CancellationToken.None);
        shared = await new CalendarExternalEntryReader(db).GetEntriesAsync([member], day, day.AddDays(1), CancellationToken.None);
        shared.Should().ContainSingle().Which.Title.Should().Be("Work");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnotherHouseholdMemberCannotChangeCalendarOrEventSharing(bool isManager)
    {
        var (db, family, member, connection, feed, entry, user) = await Seed();
        var household = new SharingHousehold(family, Guid.NewGuid(), user, isManager);
        var auth = new StubCalendarAuthorizationService();
        var setFeed = () => new SetCalendarFeedSharing.Handler(db, auth, household).Handle(
            new(family, member, connection, feed, new("label", "Work"), user), CancellationToken.None);
        var setEntry = () => new SetCalendarEntrySharing.Handler(db, auth, household).Handle(
            new(family, member, connection, entry, new("full", null), user), CancellationToken.None);
        var getEntry = () => new GetCalendarEntrySharing.Handler(db, auth, household).Handle(
            new(family, member, entry, user), CancellationToken.None);
        await getEntry.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.AccessDenied);
        await setFeed.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.AccessDenied);
        await setEntry.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.AccessDenied);
        (await db.Set<ExternalCalendarFeed>().SingleAsync()).DefaultSharingLabel.Should().BeNull();
        (await db.Set<ExternalCalendarEntry>().SingleAsync()).SharingOverrideMode.Should().BeNull();
    }

    [Fact]
    public async Task GoogleOwnerOnlyFeedIsAbsentFromSharedReadsUntilOwnerSharesIt()
    {
        var (db, family, member, connection, feed, entry, user) = await Seed(ExternalCalendarProvider.Google);
        var owner = new SharingHousehold(family, member, user);
        var other = new SharingHousehold(family, Guid.NewGuid(), user, isManager: true, agendaMember: member);
        var auth = new StubCalendarAuthorizationService();
        var reader = new CalendarExternalEntryReader(db);
        var day = DateOnly.FromDateTime(DateTime.UtcNow);
        var ct = CancellationToken.None;

        (await reader.GetEntriesAsync([member], day, day.AddDays(1), ct)).Should().BeEmpty();
        var agenda = new GetMemberAgenda.Handler(db, other, auth, TestLists.Reader(db));
        (await agenda.Handle(new(family, member, null, null, user), ct)).Items
            .Should().NotContain(item => item.Type == "external-calendar-entry");
        var unauthorized = () => new GetExternalCalendarEntry.Handler(db, auth, other)
            .Handle(new(family, member, entry, user), ct);
        await unauthorized.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.EventNotFound);
        (await new GetExternalCalendarEntry.Handler(db, auth, owner)
            .Handle(new(family, member, entry, user), ct)).Title.Should().Be("Existing event");

        await new SetCalendarFeedSharing.Handler(db, auth, owner).Handle(
            new(family, member, connection, feed, new("label", "Work", true), user), ct);
        var shared = Assert.Single(await reader.GetEntriesAsync([member], day, day.AddDays(1), ct));
        Assert.Equal("Work", shared.Title);
        Assert.Null(shared.Location);

        await new SetCalendarFeedSharing.Handler(db, auth, owner).Handle(
            new(family, member, connection, feed, new("full", null, false), user), ct);
        (await reader.GetEntriesAsync([member], day, day.AddDays(1), ct)).Should().BeEmpty();
    }

    [Fact]
    public async Task HostedAgendaReadsCanOmitGoogleEntriesWhilePersonalAgendaKeepsThem()
    {
        var (db, family, member, _, _, _, user) = await Seed(ExternalCalendarProvider.Google);
        var owner = new SharingHousehold(family, member, user);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var reader = new CalendarExternalEntryReader(db);

        (await reader.GetEntriesAsync([member], today, today.AddDays(1), CancellationToken.None, privateOwner: member))
            .Should().ContainSingle();
        (await reader.GetEntriesAsync([member], today, today.AddDays(1), CancellationToken.None,
            privateOwner: member, includeGoogleCalendarEntries: false)).Should().BeEmpty();

        var agenda = new GetMemberAgenda.Handler(db, owner, new StubCalendarAuthorizationService(), TestLists.Reader(db));
        (await agenda.Handle(new(family, member, null, null, user), CancellationToken.None))
            .Items.Should().ContainSingle(item => item.Type == "external-calendar-entry");
        (await agenda.Handle(new(family, member, null, null, user, IncludeGoogleCalendarEntries: false), CancellationToken.None))
            .Items.Should().NotContain(item => item.Type == "external-calendar-entry");
    }

    [Fact]
    public async Task GoogleAllDayReaderKeepsTheExclusiveEndAndDetailShowsTheLastDay()
    {
        var (db, family, member, _, _, entryId, user) = await Seed(ExternalCalendarProvider.Google);
        var owner = new SharingHousehold(family, member, user);
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync();
        entry.IsAllDay = true;
        entry.OriginalTimezone = "Europe/Madrid";
        entry.StartsAtUtc = new DateTime(2026, 3, 28, 23, 0, 0, DateTimeKind.Utc);
        entry.EndsAtUtc = new DateTime(2026, 3, 30, 22, 0, 0, DateTimeKind.Utc);
        await db.SaveChangesAsync();

        var ct = CancellationToken.None;
        var first = new DateOnly(2026, 3, 29);
        var end = first.AddDays(2);
        var reader = new CalendarExternalEntryReader(db);
        var record = Assert.Single(await reader.GetEntriesAsync([member], first, end, ct, privateOwner: member));
        Assert.Equal(first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), record.StartsAtUtc);
        Assert.Equal(end.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), record.EndsAtUtc);
        Assert.Empty(await reader.GetEntriesAsync([member], end, end.AddDays(1), ct, privateOwner: member));

        var detail = await new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), owner)
            .Handle(new(family, member, entryId, user), ct);
        Assert.Equal(("2026-03-29", "2026-03-30"), (detail.Date, detail.EndDate));
        Assert.Null(detail.Time);
        Assert.Null(detail.EndTime);
    }

    [Fact]
    public async Task PrivateGoogleTimedDetailUsesTheHouseholdTimeZone()
    {
        var (db, family, member, _, _, entryId, user) = await Seed(ExternalCalendarProvider.Google);
        var owner = new SharingHousehold(family, member, user, timeZone: "Europe/Madrid");
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync();
        entry.OriginalTimezone = "America/Los_Angeles";
        entry.StartsAtUtc = new DateTime(2026, 7, 14, 22, 30, 0, DateTimeKind.Utc);
        entry.EndsAtUtc = new DateTime(2026, 7, 14, 23, 0, 0, DateTimeKind.Utc);
        await db.SaveChangesAsync();

        var detail = await new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), owner)
            .Handle(new(family, member, entryId, user), CancellationToken.None);

        Assert.Equal(("2026-07-15", "00:30", "2026-07-15", "01:00"),
            (detail.Date, detail.Time, detail.EndDate, detail.EndTime));
    }

    private static async Task<(CalendarDbContext Db, Guid Family, Guid Member, Guid Connection, Guid Feed, Guid Entry, Guid User)> Seed(
        ExternalCalendarProvider provider = ExternalCalendarProvider.Microsoft)
    {
        var db = new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var family = FamilyId.New(); var member = MemberId.New(); var connection = ExternalCalendarConnectionId.New();
        var now = DateTime.UtcNow;
        db.Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(connection, family, member,
            provider, "account", "owner@example.test", null, null, now));
        var feed = ExternalCalendarFeed.Create(connection, "calendar", "Calendar", true, true, now);
        db.Set<ExternalCalendarFeed>().Add(feed);
        var entry = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entry, ConnectionId = connection.Value, FeedId = feed.Id, Provider = ExternalCalendarProviderNames.ToProviderString(provider),
            ExternalEventId = "provider-id", Title = "Existing event", Status = "confirmed", ProviderSensitivity = "normal",
            Location = "Secret location", ParticipantSummaryJson = "[\"Secret participant\"]",
            OpenInProviderUrl = "https://example.test/secret",
            StartsAtUtc = now, LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();
        return (db, family.Value, member.Value, connection.Value, feed.Id, entry, Guid.NewGuid());
    }

    private sealed class SharingHousehold(Guid family, Guid member, Guid user, bool isManager = false,
        Guid? agendaMember = null, string? timeZone = null) : IHouseholdReader
    {
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct) =>
            Task.FromResult<HouseholdMember?>(familyId == family && userId == user
                ? new(member, "Member", "Member", user, "Adult", isManager) : null);
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            Task.FromResult<HouseholdMember?>(familyId == family && memberId == agendaMember
                ? new(memberId, "Agenda member", "Agenda member", null, "Adult", false) : null);
        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            Task.FromResult(familyId == family && (memberId == member || memberId == agendaMember));
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<HouseholdSettings?>(timeZone is null ? null : new(timeZone, null, null, null));
    }
}
