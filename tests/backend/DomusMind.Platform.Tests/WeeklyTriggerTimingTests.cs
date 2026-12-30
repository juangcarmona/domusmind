using DomusMind.Modules.Platform.Triggers;
using FluentAssertions;

namespace DomusMind.Platform.Tests;

public sealed class WeeklyTriggerTimingTests
{
    private static readonly TimeZoneInfo Madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
    private static readonly DateTimeOffset Friday = new(2027, 1, 15, 5, 0, 0, TimeSpan.Zero);

    [Fact]
    public void One_schedule_uses_the_weekday_and_weekend_times_in_the_selected_zone()
    {
        TimeOnly?[] week = [new(10, 0), new(8, 0), new(8, 0), new(8, 0), new(8, 0), new(8, 0), new(10, 0)];

        var dates = TriggerTiming.Next(new(8, 0), Madrid, Friday, 4, week).Select(slot => slot.DueAt);

        dates.Should().Equal(Friday.AddHours(2), Friday.AddDays(1).AddHours(4),
            Friday.AddDays(2).AddHours(4), Friday.AddDays(3).AddHours(2));
    }

    [Fact]
    public void Excluded_days_do_not_produce_slots_and_the_latest_selected_day_respects_the_fence()
    {
        TimeOnly?[] week = [null, null, null, null, null, new(8, 0), null];
        var now = Friday.AddDays(3);
        var due = TriggerTiming.LatestDue(new(8, 0), Madrid, now, null, Friday, week);

        due.Should().NotBeNull();
        due!.DueAt.Should().Be(Friday.AddHours(2));
        TriggerTiming.LatestDue(new(8, 0), Madrid, now, due.LocalDate, Friday, week).Should().BeNull();
        TriggerTiming.LatestDue(new(8, 0), Madrid, now, null, Friday.AddHours(3), week).Should().BeNull();
    }
}
