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

    private static async Task<(CalendarDbContext Db, Guid Family, Guid Member, Guid Connection, Guid Feed, Guid Entry, Guid User)> Seed()
    {
        var db = new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var family = FamilyId.New(); var member = MemberId.New(); var connection = ExternalCalendarConnectionId.New();
        var now = DateTime.UtcNow;
        db.Set<ExternalCalendarConnection>().Add(ExternalCalendarConnection.Connect(connection, family, member,
            ExternalCalendarProvider.Microsoft, "account", "owner@example.test", null, null, now));
        var feed = ExternalCalendarFeed.Create(connection, "calendar", "Calendar", true, true, now);
        db.Set<ExternalCalendarFeed>().Add(feed);
        var entry = Guid.NewGuid();
        db.Set<ExternalCalendarEntry>().Add(new ExternalCalendarEntry
        {
            Id = entry, ConnectionId = connection.Value, FeedId = feed.Id, Provider = "microsoft",
            ExternalEventId = "provider-id", Title = "Existing event", Status = "confirmed", ProviderSensitivity = "normal",
            Location = "Secret location", ParticipantSummaryJson = "[\"Secret participant\"]",
            OpenInProviderUrl = "https://example.test/secret",
            StartsAtUtc = now, LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();
        return (db, family.Value, member.Value, connection.Value, feed.Id, entry, Guid.NewGuid());
    }

    private sealed class SharingHousehold(Guid family, Guid member, Guid user, bool isManager = false) : IHouseholdReader
    {
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct) =>
            Task.FromResult<HouseholdMember?>(familyId == family && userId == user
                ? new(member, "Member", "Member", user, "Adult", isManager) : null);
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            Task.FromResult(familyId == family && memberId == member);
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) => Task.FromResult<HouseholdSettings?>(null);
    }
}
