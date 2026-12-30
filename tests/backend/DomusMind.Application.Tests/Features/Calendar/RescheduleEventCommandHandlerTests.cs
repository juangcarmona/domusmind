using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class RescheduleEventCommandHandlerTests
{
    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static RescheduleEvent.Handler BuildHandler(
        CalendarDbContext db,
        StubCalendarAuthorizationService? auth = null)
        => new(db, new StubCalendarEventLogWriter(), auth ?? new StubCalendarAuthorizationService(), StubCalendarHouseholdReader.Everyone);

    private static async Task<(CalendarDbContext Db, Domain.Calendar.CalendarEvent Evt)> BuildWithEventAsync()
    {
        var db = CreateDb();
        var calendarEvent = CalendarTestHelpers.MakeEvent(
            FamilyId.New(), "Soccer Training",
            new DateOnly(2026, 4, 1));
        db.Set<Domain.Calendar.CalendarEvent>().Add(calendarEvent);
        await db.SaveChangesAsync();
        calendarEvent.ClearDomainEvents();
        return (db, calendarEvent);
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var (db, evt) = await BuildWithEventAsync();
        var newDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3));
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new RescheduleEvent.Command(evt.Id.Value, newDate.ToString("yyyy-MM-dd"), null, newDate.ToString("yyyy-MM-dd"), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        result.CalendarEventId.Should().Be(evt.Id.Value);
        result.Date.Should().Be(newDate.ToString("yyyy-MM-dd"));
        result.Status.Should().Be("Scheduled");
    }

    [Fact]
    public async Task Handle_PersistsNewStartTime()
    {
        var (db, evt) = await BuildWithEventAsync();
        var newDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5));
        var handler = BuildHandler(db);

        await handler.Handle(
            new RescheduleEvent.Command(evt.Id.Value, newDate.ToString("yyyy-MM-dd"), null, newDate.ToString("yyyy-MM-dd"), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<Domain.Calendar.CalendarEvent>()
            .SingleOrDefaultAsync(e => e.Id == evt.Id);
        saved!.Time.Date.Should().Be(newDate);
    }

    [Fact]
    public async Task Handle_WithTitleAndDescription_UpdatesEventDetails()
    {
        var (db, evt) = await BuildWithEventAsync();
        var newDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(6));
        var handler = BuildHandler(db);

        await handler.Handle(
            new RescheduleEvent.Command(
                evt.Id.Value,
                newDate.ToString("yyyy-MM-dd"),
                null,
                newDate.ToString("yyyy-MM-dd"),
                null,
                "Updated event title",
                "Updated description",
                null,
                Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<Domain.Calendar.CalendarEvent>()
            .SingleOrDefaultAsync(e => e.Id == evt.Id);
        saved!.Title.Value.Should().Be("Updated event title");
        saved.Description.Should().Be("Updated description");
    }

    [Fact]
    public async Task Handle_EventNotFound_ThrowsCalendarException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RescheduleEvent.Command(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd"), null, null, null, null, null, null, Guid.NewGuid()),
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
            new RescheduleEvent.Command(evt.Id.Value, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd"), null, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd"), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_CancelledEvent_ThrowsCalendarException()
    {
        var (db, evt) = await BuildWithEventAsync();
        evt.Cancel();
        await db.SaveChangesAsync();
        evt.ClearDomainEvents();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RescheduleEvent.Command(evt.Id.Value, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd"), null, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd"), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.EventAlreadyCancelled);
    }
}
