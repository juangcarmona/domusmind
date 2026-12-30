using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class CancelEventCommandHandlerTests
{
    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CancelEvent.Handler BuildHandler(
        CalendarDbContext db,
        StubCalendarAuthorizationService? auth = null)
        => new(db, new StubCalendarEventLogWriter(), auth ?? new StubCalendarAuthorizationService(), StubCalendarHouseholdReader.Everyone);

    private static async Task<(CalendarDbContext Db, Domain.Calendar.CalendarEvent Evt)> BuildWithEventAsync()
    {
        var db = CreateDb();
        var calendarEvent = CalendarTestHelpers.MakeEvent(
            FamilyId.New(), "Dentist Appointment",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)));
        db.Set<Domain.Calendar.CalendarEvent>().Add(calendarEvent);
        await db.SaveChangesAsync();
        calendarEvent.ClearDomainEvents();
        return (db, calendarEvent);
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsCancelledStatus()
    {
        var (db, evt) = await BuildWithEventAsync();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new CancelEvent.Command(evt.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        result.CalendarEventId.Should().Be(evt.Id.Value);
        result.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task Handle_PersistsCancelledStatusToDatabase()
    {
        var (db, evt) = await BuildWithEventAsync();
        var handler = BuildHandler(db);

        await handler.Handle(
            new CancelEvent.Command(evt.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<Domain.Calendar.CalendarEvent>()
            .SingleOrDefaultAsync(e => e.Id == evt.Id);
        saved!.Status.Should().Be(EventStatus.Cancelled);
    }

    [Fact]
    public async Task Handle_EventNotFound_ThrowsCalendarException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new CancelEvent.Command(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.EventNotFound);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsCalendarException()
    {
        var (db, evt) = await BuildWithEventAsync();
        var auth = new StubCalendarAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db, auth);

        var act = () => handler.Handle(
            new CancelEvent.Command(evt.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_AlreadyCancelled_ThrowsCalendarException()
    {
        var (db, evt) = await BuildWithEventAsync();
        evt.Cancel();
        await db.SaveChangesAsync();
        evt.ClearDomainEvents();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new CancelEvent.Command(evt.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.EventAlreadyCancelled);
    }
}
