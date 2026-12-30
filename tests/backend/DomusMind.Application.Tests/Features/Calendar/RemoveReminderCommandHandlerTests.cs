using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class RemoveReminderCommandHandlerTests
{
    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static RemoveReminder.Handler BuildHandler(
        CalendarDbContext db,
        StubCalendarAuthorizationService? auth = null)
        => new(db, new StubCalendarEventLogWriter(), auth ?? new StubCalendarAuthorizationService(), StubCalendarHouseholdReader.Everyone);

    private static async Task<(CalendarDbContext Db, Domain.Calendar.CalendarEvent Evt)> BuildWithEventAsync()
    {
        var db = CreateDb();
        var calendarEvent = CalendarTestHelpers.MakeEvent(
            FamilyId.New(), "Grocery Run",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)));
        db.Set<Domain.Calendar.CalendarEvent>().Add(calendarEvent);
        await db.SaveChangesAsync();
        calendarEvent.ClearDomainEvents();
        return (db, calendarEvent);
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var (db, evt) = await BuildWithEventAsync();
        evt.AddReminder(45);
        await db.SaveChangesAsync();
        evt.ClearDomainEvents();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new RemoveReminder.Command(evt.Id.Value, 45, Guid.NewGuid()),
            CancellationToken.None);

        result.CalendarEventId.Should().Be(evt.Id.Value);
        result.MinutesBefore.Should().Be(45);
    }

    [Fact]
    public async Task Handle_EventNotFound_ThrowsCalendarException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RemoveReminder.Command(Guid.NewGuid(), 30, Guid.NewGuid()),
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
            new RemoveReminder.Command(evt.Id.Value, 30, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_OffsetNotFound_ThrowsCalendarException()
    {
        var (db, evt) = await BuildWithEventAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RemoveReminder.Command(evt.Id.Value, 120, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.ReminderOffsetNotFound);
    }

    [Fact]
    public async Task Handle_CancelledEvent_ThrowsEventAlreadyCancelled()
    {
        var (db, evt) = await BuildWithEventAsync();
        evt.AddReminder(30);
        evt.Cancel();
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RemoveReminder.Command(evt.Id.Value, 30, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.EventAlreadyCancelled);
        evt.ReminderOffsets.Should().ContainSingle().Which.Should().Be(30);
    }
}
