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
}
