using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class RemoveEventParticipantCommandHandlerTests
{
    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static RemoveEventParticipant.Handler BuildHandler(
        CalendarDbContext db,
        StubCalendarAuthorizationService? auth = null)
        => new(db, new StubCalendarEventLogWriter(), auth ?? new StubCalendarAuthorizationService(), StubCalendarHouseholdReader.Everyone);

    private static async Task<(CalendarDbContext Db, Domain.Calendar.CalendarEvent Evt)> BuildWithEventAsync()
    {
        var db = CreateDb();
        var calendarEvent = CalendarTestHelpers.MakeEvent(
            FamilyId.New(), "Movie Night",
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
        var memberId = Guid.NewGuid();
        evt.AddParticipant(MemberId.From(memberId));
        await db.SaveChangesAsync();
        evt.ClearDomainEvents();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new RemoveEventParticipant.Command(evt.Id.Value, memberId, Guid.NewGuid()),
            CancellationToken.None);

        result.CalendarEventId.Should().Be(evt.Id.Value);
        result.MemberId.Should().Be(memberId);
    }

    [Fact]
    public async Task Handle_EventNotFound_ThrowsCalendarException()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RemoveEventParticipant.Command(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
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
            new RemoveEventParticipant.Command(evt.Id.Value, Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_ParticipantNotFound_ThrowsCalendarException()
    {
        var (db, evt) = await BuildWithEventAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RemoveEventParticipant.Command(evt.Id.Value, Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.ParticipantNotFound);
    }

    [Fact]
    public async Task Handle_CancelledEvent_ThrowsEventAlreadyCancelled()
    {
        var (db, evt) = await BuildWithEventAsync();
        var memberId = MemberId.New();
        evt.AddParticipant(memberId);
        evt.Cancel();
        await db.SaveChangesAsync();
        var handler = BuildHandler(db);

        var act = () => handler.Handle(
            new RemoveEventParticipant.Command(evt.Id.Value, memberId.Value, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.EventAlreadyCancelled);
        evt.ParticipantIds.Should().ContainSingle().Which.Should().Be(memberId);
    }
}
