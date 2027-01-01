namespace DomusMind.Modules.Family.Contracts;

/// <summary>When a reminder of an activity is sent, in the time of the household. A Plan without a time starts at midnight.</summary>
public static class ReminderTiming
{
    /// <summary>A reminder that waits is useful only if the activity starts at least this long after quiet hours end.</summary>
    private static readonly TimeSpan Useful = TimeSpan.FromHours(1);

    /// <summary>Leaves time to send it before quiet hours start.</summary>
    private static readonly TimeSpan BeforeQuietHours = TimeSpan.FromMinutes(5);

    public static DateTime FallsAt(DateOnly date, TimeOnly? time, int minutesBefore) =>
        date.ToDateTime(time ?? TimeOnly.MinValue).AddMinutes(-minutesBefore);

    public static DateTime BeforeQuietHoursOn(DateOnly date, QuietHours quiet)
    {
        var start = date.ToDateTime(quiet.Start);
        var end = date.ToDateTime(quiet.End);
        if (end > start) end = end.AddDays(-1);
        // A short waking window starts later than the usual five-minute margin.
        return start - BeforeQuietHours < end ? end : start - BeforeQuietHours;
    }

    public static DateTime SentAt(DateTime? activityStarts, DateTime fallsAt, QuietHours quiet, bool atItsOwnTime)
    {
        var time = TimeOnly.FromDateTime(fallsAt);
        if (atItsOwnTime || !quiet.Contains(time)) return fallsAt;

        var end = fallsAt.Date + quiet.End.ToTimeSpan();
        if (end <= fallsAt) end = end.AddDays(1);
        if (activityStarts >= end + Useful) return end;

        // It would arrive too late to help, so it goes just before quiet hours start.
        var start = fallsAt.Date + quiet.Start.ToTimeSpan();
        if (start > fallsAt) start = start.AddDays(-1);
        return BeforeQuietHoursOn(DateOnly.FromDateTime(start), quiet);
    }
}
