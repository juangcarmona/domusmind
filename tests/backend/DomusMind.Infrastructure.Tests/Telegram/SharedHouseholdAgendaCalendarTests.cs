using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class SharedHouseholdAgendaCalendarTests
{
    [Fact]
    public void Two_day_google_event_stays_busy_through_its_second_day()
    {
        var first = new DateOnly(2026, 3, 29);
        var entry = new ExternalCalendarEntryRecord(Guid.NewGuid(), Guid.NewGuid(), "Private title",
            first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            first.AddDays(2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            true, "confirmed", null, null, null, "Google");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");

        var row = SharedHouseholdAgendaProjection.CalendarRow(entry, "Member", details: false, zone);

        Assert.Equal("Ocupado", row.Title);
        Assert.Equal(first, row.Date);
        Assert.Equal(first.AddDays(1), row.EndDate);
        Assert.Null(row.Time);
        Assert.Null(row.EndTime);
    }
}
