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

    private static async Task<(CalendarDbContext Db, Guid FamilyId, Guid MemberId, Guid EntryId)> SeedEntry(bool selected = true)
    {
        var db = new CalendarDbContext(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var now = DateTime.UtcNow;
        var familyId = FamilyId.New();
        var memberId = MemberId.New();
        var family = Domain.Family.Family.Create(familyId, FamilyName.Create("Family"), null, now);
        family.AddMember(memberId, MemberName.Create("Member"), MemberRole.Adult, now);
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
            LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now
        });
        await db.SaveChangesAsync();
        return (db, familyId.Value, memberId.Value, entryId);
    }
}
