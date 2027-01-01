using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Application.Tests.Features.Calendar;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class CreateLinkedListForEventCommandHandlerTests
{
    private static ListsDbContext CreateDb()
        => new(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CreateLinkedListForEvent.Handler BuildHandler(
        ListsDbContext? db = null,
        StubListAuthorizationService? auth = null,
        StubCalendarPlanReader? plans = null)
    {
        var context = db ?? CreateDb();
        return new CreateLinkedListForEvent.Handler(
            context, new StubListEventLogWriter(),
            auth ?? new StubListAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader(),
            plans ?? new StubCalendarPlanReader());
    }

    private static async Task<(ListsDbContext db, CalendarEvent calendarEvent, Guid familyId, StubCalendarPlanReader plans)> SeedEventAsync()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var calendarEvent = CalendarTestHelpers.MakeEvent(familyId, "Birthday Party", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)));
        var references = new StubCalendarPlanReader();
        references.Add(familyId.Value, calendarEvent.Id.Value, calendarEvent.Title.Value);
        await db.SaveChangesAsync();
        return (db, calendarEvent, familyId.Value, references);
    }

    [Fact]
    public async Task Handle_CreatesLinkedList_WithDefaultName()
    {
        var (db, evt, familyId, references) = await SeedEventAsync();
        var handler = BuildHandler(db: db, plans: references);

        var result = await handler.Handle(
            new CreateLinkedListForEvent.Command(evt.Id.Value, familyId, null, Guid.NewGuid()),
            CancellationToken.None);

        result.Name.Should().Be("Birthday Party checklist");
        result.LinkedPlanId.Should().Be(evt.Id.Value);
    }

    [Fact]
    public async Task Handle_CreatesLinkedList_WithCustomName()
    {
        var (db, evt, familyId, references) = await SeedEventAsync();
        var handler = BuildHandler(db: db, plans: references);

        var result = await handler.Handle(
            new CreateLinkedListForEvent.Command(evt.Id.Value, familyId, "Things to bring", Guid.NewGuid()),
            CancellationToken.None);

        result.Name.Should().Be("Things to bring");
    }

    [Fact]
    public async Task Handle_PersistsListToDatabase()
    {
        var (db, evt, familyId, references) = await SeedEventAsync();
        var handler = BuildHandler(db: db, plans: references);

        var result = await handler.Handle(
            new CreateLinkedListForEvent.Command(evt.Id.Value, familyId, null, Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<SharedList>()
            .SingleOrDefaultAsync(l => l.Id == ListId.From(result.ListId));
        saved.Should().NotBeNull();
        saved!.LinkedEntityType.Should().Be("CalendarEvent");
        saved!.LinkedEntityId.Should().Be(evt.Id.Value);
    }

    [Fact]
    public async Task Handle_CalendarEventNotFound_ThrowsListException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db: db);

        var act = async () => await handler.Handle(
            new CreateLinkedListForEvent.Command(Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_CalendarEventFromDifferentFamily_ThrowsListException()
    {
        var (db, evt, _, references) = await SeedEventAsync();
        var handler = BuildHandler(db: db, plans: references);

        // Use a different familyId
        var act = async () => await handler.Handle(
            new CreateLinkedListForEvent.Command(evt.Id.Value, Guid.NewGuid(), null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsListException()
    {
        var (db, evt, familyId, references) = await SeedEventAsync();
        var auth = new StubListAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db: db, auth: auth);

        var act = async () => await handler.Handle(
            new CreateLinkedListForEvent.Command(evt.Id.Value, familyId, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.AccessDenied);
    }
}
