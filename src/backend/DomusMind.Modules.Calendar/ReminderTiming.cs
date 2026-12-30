using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

/// <summary>When a reminder of a Plan is sent, in the time of the household. A Plan without a time starts at midnight.</summary>
internal static class ReminderTiming
{
    /// <summary>A reminder that waits is useful only if the Plan starts at least this long after quiet hours end.</summary>
    private static readonly TimeSpan Useful = TimeSpan.FromHours(1);

    /// <summary>Leaves time to send it before quiet hours start.</summary>
    private static readonly TimeSpan BeforeQuietHours = TimeSpan.FromMinutes(5);

    internal static DateTime FallsAt(DateOnly date, TimeOnly? time, int minutesBefore) =>
        date.ToDateTime(time ?? TimeOnly.MinValue).AddMinutes(-minutesBefore);

    internal static DateTime SentAt(DateTime planStarts, DateTime fallsAt, QuietHours quiet, bool atItsOwnTime)
    {
        var time = TimeOnly.FromDateTime(fallsAt);
        if (atItsOwnTime || !quiet.Contains(time)) return fallsAt;

        var end = fallsAt.Date + quiet.End.ToTimeSpan();
        if (end <= fallsAt) end = end.AddDays(1);
        if (planStarts >= end + Useful) return end;

        // It would arrive too late to help, so it goes just before quiet hours start.
        var start = fallsAt.Date + quiet.Start.ToTimeSpan();
        if (start > fallsAt) start = start.AddDays(-1);
        return start - BeforeQuietHours;
    }
}
