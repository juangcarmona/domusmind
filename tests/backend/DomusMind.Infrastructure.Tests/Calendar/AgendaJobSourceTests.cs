using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace DomusMind.Infrastructure.Tests.Calendar;

/// <summary>The household Agenda as a watched source (issue #452): a version that changes with the next fourteen days, and only for its own household.</summary>
public sealed class AgendaJobSourceTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 15, 8, 0, 0, TimeSpan.Zero);
    private readonly FakeTimeProvider clock = new(Now);
    private readonly Guid household = Guid.NewGuid();

    private CalendarDbContext Open(string name) =>
        new(new DbContextOptionsBuilder<CalendarDbContext>().UseInMemoryDatabase(name).Options);

    private CalendarEvent Plan(Guid family, string title, DateOnly date, bool cancelled = false)
    {
        var plan = CalendarEvent.Create(CalendarEventId.New(), FamilyId.From(family), EventTitle.Create(title), null,
            EventTime.Moment(date, new TimeOnly(10, 0)), HexColor.From("#AABBCC"), Now.UtcDateTime);
        if (cancelled) plan.Cancel();
        return plan;
    }

    [Fact]
    public async Task The_version_changes_when_a_plan_in_the_next_fourteen_days_changes_and_not_for_a_plan_outside_them()
    {
        var name = Guid.NewGuid().ToString();
        await using var db = Open(name);
        db.CalendarEvents.Add(Plan(household, "Dentist", new DateOnly(2027, 1, 18)));
        await db.SaveChangesAsync();
        var source = new AgendaJobSource(db, clock);

        var first = await source.ReadAsync(household, household.ToString("D"), CancellationToken.None);
        db.CalendarEvents.Add(Plan(household, "Next spring", new DateOnly(2027, 4, 1)));
        await db.SaveChangesAsync();
        var unchanged = await source.ReadAsync(household, household.ToString("D"), CancellationToken.None);
        db.CalendarEvents.Add(Plan(household, "School trip", new DateOnly(2027, 1, 20)));
        await db.SaveChangesAsync();
        var changed = await source.ReadAsync(household, household.ToString("D"), CancellationToken.None);

        first.Status.Should().Be(JobSourceStatus.Available);
        first.Content.Should().Contain("Dentist");
        unchanged.Version.Should().Be(first.Version);
        changed.Version.Should().NotBe(first.Version);
        changed.Content.Should().Contain("School trip").And.NotContain("Next spring");
    }

    [Fact]
    public async Task A_cancelled_plan_and_another_household_are_left_out_and_a_foreign_record_is_not_allowed()
    {
        await using var db = Open(Guid.NewGuid().ToString());
        var other = Guid.NewGuid();
        db.CalendarEvents.AddRange(
            Plan(household, "Cancelled party", new DateOnly(2027, 1, 18), cancelled: true),
            Plan(other, "Neighbour barbecue", new DateOnly(2027, 1, 18)));
        await db.SaveChangesAsync();
        var source = new AgendaJobSource(db, clock);

        var own = await source.ReadAsync(household, household.ToString("D"), CancellationToken.None);
        var foreign = await source.ReadAsync(household, other.ToString("D"), CancellationToken.None);
        var garbage = await source.ReadAsync(household, "not-a-record", CancellationToken.None);

        own.Content.Should().NotContain("Cancelled party").And.NotContain("Neighbour barbecue");
        foreign.Status.Should().Be(JobSourceStatus.NotAllowed);
        garbage.Status.Should().Be(JobSourceStatus.NotAllowed);
    }
}
