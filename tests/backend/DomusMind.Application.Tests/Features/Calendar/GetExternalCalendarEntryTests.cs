using DomusMind.Application.Tests.Features.Lists;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class GetExternalCalendarEntryTests
{
    [Fact]
    public async Task HouseholdMemberCanReadAnotherMembersExternalEntry()
    {
        var (db, familyId, memberId, entryId) = await SeedEntry();
        var handler = new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), TestCalendar.Household(db));

        var result = await handler.Handle(new(familyId, memberId, entryId, Guid.NewGuid()), CancellationToken.None);

        result.Title.Should().Be("Family appointment");
    }

    [Fact]
    public async Task TimesFollowTheHouseholdTimeZone()
    {
        var (db, familyId, memberId, entryId) = await SeedEntry(timeZone: "Europe/Madrid");
        var entry = await db.Set<ExternalCalendarEntry>().SingleAsync();
        entry.StartsAtUtc = new DateTime(2026, 7, 14, 22, 30, 0, DateTimeKind.Utc);
        entry.EndsAtUtc = new DateTime(2026, 7, 14, 23, 0, 0, DateTimeKind.Utc);
        await db.SaveChangesAsync();
        var handler = new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), TestCalendar.Household(db));

        var result = await handler.Handle(new(familyId, memberId, entryId, Guid.NewGuid()), CancellationToken.None);

        (result.Date, result.Time, result.EndDate, result.EndTime).Should().Be(("2026-07-15", "00:30", "2026-07-15", "01:00"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("private")]
    [InlineData("PRIVATE")]
    [InlineData(" Private ")]
    [InlineData("unknownFutureValue")]
    public async Task PrivateOrUnknownPrivacyIsBusyInDetailAndHouseholdGrid(string? sensitivity)
    {
        var (db, familyId, memberId, entryId) = await SeedEntry(sensitivity: sensitivity);
        var handler = new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), TestCalendar.Household(db));

        var detail = await handler.Handle(new(familyId, memberId, entryId, Guid.NewGuid()), CancellationToken.None);
        detail.Title.Should().Be("Busy");
        detail.Date.Should().NotBeNullOrEmpty();
        detail.Time.Should().NotBeNullOrEmpty();
        detail.Location.Should().BeNull();
        detail.OpenInProviderUrl.Should().BeNull();
        detail.CalendarName.Should().BeNull();
        detail.ProviderLabel.Should().BeNull();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var entries = await new CalendarExternalEntryReader(db).GetEntriesAsync([memberId], today, today.AddDays(1), CancellationToken.None);
        entries.Should().ContainSingle();
        entries[0].Title.Should().Be("Busy");
        entries[0].Location.Should().BeNull();
        entries[0].OpenInProviderUrl.Should().BeNull();
        entries[0].CalendarName.Should().BeNull();

        var agenda = new GetMemberAgenda.Handler(db, TestCalendar.Household(db),
            new StubCalendarAuthorizationService(), TestLists.Reader(db));
        var result = await agenda.Handle(new(familyId, memberId, null, null, Guid.NewGuid()), CancellationToken.None);
        var item = result.Items.Should().ContainSingle(x => x.Type == "external-calendar-entry").Subject;
        item.Title.Should().Be("Busy");
        item.Location.Should().BeNull();
        item.ParticipantSummary.Should().BeNull();
        item.ExternalEventId.Should().BeNull();
        item.OpenInProviderUrl.Should().BeNull();
        item.OriginalTimezone.Should().BeNull();
        item.InternalOriginalTimezone.Should().Be("Europe/Madrid");
        System.Text.Json.JsonSerializer.Serialize(item).Should().NotContain("Europe/Madrid");
    }

    [Fact]
    public async Task RecordedSyncWindowLimitsEveryAgendaReadButMissingWindowPreservesExistingEntries()
    {
        var (db, familyId, memberId, entryId) = await SeedEntry();
        var feed = await db.Set<ExternalCalendarFeed>().SingleAsync();
        var now = DateTime.UtcNow;
        feed.RecordSyncWindow(now.AddDays(2), now.AddDays(3), now);
        await db.SaveChangesAsync();
        var detail = new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), TestCalendar.Household(db));
        var read = () => detail.Handle(new(familyId, memberId, entryId, Guid.NewGuid()), CancellationToken.None);
        await read.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.EventNotFound);
        var today = DateOnly.FromDateTime(now);
        (await new CalendarExternalEntryReader(db).GetEntriesAsync([memberId], today, today.AddDays(1), CancellationToken.None)).Should().BeEmpty();
        var agenda = new GetMemberAgenda.Handler(db, TestCalendar.Household(db),
            new StubCalendarAuthorizationService(), TestLists.Reader(db));
        (await agenda.Handle(new(familyId, memberId, null, null, Guid.NewGuid()), CancellationToken.None))
            .Items.Should().NotContain(x => x.Type == "external-calendar-entry");

        feed.InvalidateDeltaState(now);
        await db.SaveChangesAsync();
        (await read()).Title.Should().Be("Family appointment");
        (await new CalendarExternalEntryReader(db).GetEntriesAsync([memberId], today, today.AddDays(1), CancellationToken.None)).Should().ContainSingle();
        (await agenda.Handle(new(familyId, memberId, null, null, Guid.NewGuid()), CancellationToken.None))
            .Items.Should().ContainSingle(x => x.Type == "external-calendar-entry");
    }

    [Fact]
    public async Task MemberOfAnotherHouseholdCannotBeReadThroughAnAccessibleHousehold()
    {
        var (db, _, memberId, entryId) = await SeedEntry();
        var ownFamilyId = FamilyId.New();
        var ownFamily = Domain.Family.Family.Create(ownFamilyId, FamilyName.Create("Other household"), null, DateTime.UtcNow);
        TestCalendar.Household(db).Add(ownFamily);
        var handler = new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), TestCalendar.Household(db));

        var act = () => handler.Handle(new(ownFamilyId.Value, memberId, entryId, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.AccessDenied);
    }

    [Fact]
    public async Task DeselectedCalendarEntryCannotBeRead()
    {
        var (db, familyId, memberId, entryId) = await SeedEntry(selected: false);
        var handler = new GetExternalCalendarEntry.Handler(db, new StubCalendarAuthorizationService(), TestCalendar.Household(db));

        var act = () => handler.Handle(new(familyId, memberId, entryId, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>().Where(e => e.Code == CalendarErrorCode.EventNotFound);
    }

    private static async Task<(CalendarDbContext Db, Guid FamilyId, Guid MemberId, Guid EntryId)> SeedEntry(bool selected = true, string? sensitivity = "normal", string? timeZone = null)
    {
        var db = new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var now = DateTime.UtcNow;
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        var family = Domain.Family.Family.Create(familyId, FamilyName.Create("Family"), null, now);
        family.AddMember(memberId, MemberName.Create("Member"), MemberRole.Adult, now);
        if (timeZone is not null) family.TryInitializeTimeZone(timeZone, now);
        TestCalendar.Household(db).Add(family);
        var connectionId = ExternalCalendarConnectionId.New();
        db.Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(connectionId, familyId, memberId,
            ExternalCalendarProvider.Microsoft, "account", "member@example.com", null, null, now));
        var feed = ExternalCalendarFeed.Create(connectionId, "calendar", "Calendar", true, selected, now);
        db.Set<ExternalCalendarFeed>().Add(feed);
        var entryId = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entryId, ConnectionId = connectionId.Value, FeedId = feed.Id, Provider = "microsoft",
            ExternalEventId = "event", Title = "Family appointment", Status = "confirmed", StartsAtUtc = now,
            ProviderSensitivity = sensitivity, Location = "Secret location", OpenInProviderUrl = "https://example.test/secret",
            ParticipantSummaryJson = "[\"Secret participant\"]", OriginalTimezone = "Europe/Madrid",
            LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();
        return (db, familyId.Value, memberId.Value, entryId);
    }
}
