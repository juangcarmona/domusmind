using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Calendar;

public sealed class ScheduleEventCommandHandlerTests
{
    private static CalendarDbContext CreateDb()
        => new(new DbContextOptionsBuilder<CalendarDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static ScheduleEvent.Handler BuildHandler(
        CalendarDbContext? db = null,
        StubCalendarAuthorizationService? auth = null)
    {
        var context = db ?? CreateDb();
        return new ScheduleEvent.Handler(
            context,
            new StubCalendarEventLogWriter(),
            auth ?? new StubCalendarAuthorizationService(), StubCalendarHouseholdReader.Everyone, new DomusMind.Application.Tests.Features.Tasks.StubAreaReader());
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var familyId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var handler = BuildHandler();

        var result = await handler.Handle(
            new ScheduleEvent.Command("School Trip", familyId, startDate.ToString("yyyy-MM-dd"), null, startDate.ToString("yyyy-MM-dd"), null, null, null, null, userId),
            CancellationToken.None);

        result.CalendarEventId.Should().NotBeEmpty();
        result.FamilyId.Should().Be(familyId);
        result.Title.Should().Be("School Trip");
        result.Date.Should().Be(startDate.ToString("yyyy-MM-dd"));
        result.Status.Should().Be("Scheduled");
    }

    [Fact]
    public async Task Handle_PersistsEventToDatabase()
    {
        var db = CreateDb();
        var handler = BuildHandler(db: db);
        var familyId = Guid.NewGuid();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));

        var result = await handler.Handle(
            new ScheduleEvent.Command("Medical Appointment", familyId, startDate.ToString("yyyy-MM-dd"), null, startDate.ToString("yyyy-MM-dd"), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<Domain.Calendar.CalendarEvent>()
            .SingleOrDefaultAsync(e => e.Id == CalendarEventId.From(result.CalendarEventId));
        saved.Should().NotBeNull();
        saved!.Title.Value.Should().Be("Medical Appointment");
    }

    [Theory]
    [InlineData(null, null, EventTimeKind.Moment)]
    [InlineData("2026-12-22", "20:45", EventTimeKind.Range)]
    public async Task Handle_PreservesAnExplicitPointOrRange(string? endDate, string? endTime, EventTimeKind kind)
    {
        using var db = CreateDb();
        var response = await BuildHandler(db).Handle(new ScheduleEvent.Command("Rehearsal", Guid.NewGuid(), "2026-12-22",
            "20:00", endDate, endTime, null, null, null, null, Guid.NewGuid()), default);
        var saved = await db.Set<CalendarEvent>().SingleAsync();
        saved.Time.Kind.Should().Be(kind);
        response.EndDate.Should().Be(endDate);
        response.EndTime.Should().Be(endTime);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyTitle_ThrowsCalendarException(string title)
    {
        var handler = BuildHandler();

        var act = () => handler.Handle(
            new ScheduleEvent.Command(title, Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd"), null, null, null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_EndBeforeStart_ThrowsCalendarException()
    {
        var handler = BuildHandler();
        var startDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5));
        var endDate = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));

        var act = () => handler.Handle(
            new ScheduleEvent.Command("Bad Event", Guid.NewGuid(), startDate.ToString("yyyy-MM-dd"), "18:00", endDate.ToString("yyyy-MM-dd"), "16:00", null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsCalendarException()
    {
        var auth = new StubCalendarAuthorizationService { CanAccess = false };
        var handler = BuildHandler(auth: auth);

        var act = () => handler.Handle(
            new ScheduleEvent.Command("Trip", Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd"), null, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd"), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<CalendarException>()
            .Where(e => e.Code == CalendarErrorCode.AccessDenied);
    }
}
