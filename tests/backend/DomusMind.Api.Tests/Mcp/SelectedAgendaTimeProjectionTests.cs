using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Mcp.Tools;

namespace DomusMind.Api.Tests.Mcp;

public sealed class SelectedAgendaTimeProjectionTests
{
    private static MemberAgendaItem Item(string type, DateTime start, DateTime? end = null,
        bool allDay = false, string? originalZone = null) => new(
        type, "Owned calendar fixture", start, end, allDay, "scheduled", false,
        null, null, null, null, null, null, null, null, null, null, null, null,
        null, null, null, null, null, null, originalZone);

    [Fact]
    public void Native_civil_time_and_imported_instant_project_to_the_same_household_time()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        var native = Item("event", new DateTime(2026, 12, 15, 11, 0, 0, DateTimeKind.Utc));
        var imported = Item("external-calendar-entry", new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc));
        Assert.Equal(SelectedAgendaTimeProjection.Project(imported, zone).StartsAtUtc,
            SelectedAgendaTimeProjection.Project(native, zone).StartsAtUtc);
    }

    [Fact]
    public void Imported_all_day_recovers_provider_calendar_labels_and_exclusive_boundary()
    {
        var item = Item("external-calendar-entry", new DateTime(2026, 12, 14, 23, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 15, 23, 0, 0, DateTimeKind.Utc), true, "Europe/Madrid");
        var projected = SelectedAgendaTimeProjection.Project(item, TimeZoneInfo.FindSystemTimeZoneById("America/New_York"));
        Assert.Equal(new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc), projected.StartsAtUtc);
        Assert.Equal(new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc), projected.EndsAtUtc);
        Assert.True(projected.AllDay);
    }

    [Fact]
    public void Missing_all_day_source_zone_is_unavailable_instead_of_a_guessed_date()
    {
        Assert.Throws<InvalidDataException>(() => SelectedAgendaTimeProjection.Project(
            Item("external-calendar-entry", DateTime.UtcNow, allDay: true), TimeZoneInfo.Utc));
    }
    [Theory]
    [InlineData("Europe/Madrid", "2026-03-29", "2026-03-28T23:30:00Z", "2026-03-29T21:30:00Z", "2026-03-29T22:00:00Z")]
    [InlineData("Europe/Madrid", "2026-10-25", "2026-10-24T22:30:00Z", "2026-10-25T22:30:00Z", "2026-10-25T23:00:00Z")]
    [InlineData("America/Los_Angeles", "2026-12-15", "2026-12-15T08:30:00Z", "2026-12-16T07:30:00Z", "2026-12-16T08:00:00Z")]
    [InlineData("America/Santiago", "2026-09-06", "2026-09-06T04:00:00Z", "2026-09-07T02:59:59Z", "2026-09-07T03:00:00Z")]
    [InlineData("America/Santiago", "2026-09-05", "2026-09-05T04:00:00Z", "2026-09-06T03:59:59Z", "2026-09-06T04:00:00Z")]
    [InlineData("America/Havana", "2026-11-01", "2026-11-01T04:00:00Z", "2026-11-01T05:00:00Z", "2026-11-02T05:00:00Z")]
    [InlineData("Pacific/Apia", "2011-12-29", "2011-12-29T10:00:00Z", "2011-12-30T09:59:59Z", "2011-12-30T10:00:00Z")]
    public void Household_day_includes_both_edges_across_offsets_and_dst_but_excludes_next_midnight(
        string zoneId, string day, string first, string last, string next)
    {
        DateTime Instant(string value) => DateTimeOffset.Parse(value).UtcDateTime;
        var date = DateOnly.Parse(day);
        var events = new[] { first, last, next }.Select(value => Item("external-calendar-entry", Instant(value)));
        var result = SelectedAgendaTimeProjection.ProjectWindow(events, date, date, TimeZoneInfo.FindSystemTimeZoneById(zoneId));
        Assert.Equal(new[] { Instant(first), Instant(last) }, result.Select(item => item.StartsAtUtc));
    }

    [Fact]
    public void Native_all_day_range_keeps_its_inclusive_last_day_and_exports_an_exclusive_end()
    {
        var first = new DateOnly(2026, 12, 15);
        var last = first.AddDays(1);
        var native = Item("event", first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            last.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), allDay: true);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        foreach (var day in new[] { first, last })
        {
            var projected = Assert.Single(SelectedAgendaTimeProjection.ProjectWindow([native], day, day, zone));
            Assert.Equal(last.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), projected.EndsAtUtc);
        }
        Assert.Empty(SelectedAgendaTimeProjection.ProjectWindow([native], last.AddDays(1), last.AddDays(1), zone));
    }

    [Fact]
    public void Native_single_day_and_imported_exclusive_all_day_dates_do_not_gain_an_extra_day()
    {
        var first = new DateOnly(2026, 12, 15);
        var next = first.AddDays(1);
        var start = first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var native = Item("event", start, allDay: true);
        var imported = Item("external-calendar-entry", start,
            next.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), allDay: true, originalZone: "UTC");
        foreach (var item in new[] { native, imported })
        {
            Assert.Single(SelectedAgendaTimeProjection.ProjectWindow([item], first, first, TimeZoneInfo.Utc));
            Assert.Empty(SelectedAgendaTimeProjection.ProjectWindow([item], next, next, TimeZoneInfo.Utc));
        }
    }

    [Fact]
    public void Nonexistent_calendar_date_is_unavailable_instead_of_an_empty_agenda()
    {
        var date = new DateOnly(2011, 12, 30);
        Assert.Throws<InvalidDataException>(() => SelectedAgendaTimeProjection.ProjectWindow([], date, date,
            TimeZoneInfo.FindSystemTimeZoneById("Pacific/Apia")));
    }

    [Fact]
    public void Unrelated_historical_native_dst_ambiguity_does_not_break_a_later_day()
    {
        var old = Item("event", new DateTime(2026, 3, 29, 2, 30, 0, DateTimeKind.Utc));
        var date = new DateOnly(2026, 12, 15);
        Assert.Empty(SelectedAgendaTimeProjection.ProjectWindow([old], date, date,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid")));
    }

}
