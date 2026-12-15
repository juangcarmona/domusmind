using DomusMind.Contracts.Calendar;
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
    public void Unrelated_historical_native_dst_ambiguity_does_not_break_a_later_day()
    {
        var old = Item("event", new DateTime(2026, 3, 29, 2, 30, 0, DateTimeKind.Utc));
        var date = new DateOnly(2026, 12, 15);
        Assert.Empty(SelectedAgendaTimeProjection.ProjectWindow([old], date, date,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid")));
    }

}
