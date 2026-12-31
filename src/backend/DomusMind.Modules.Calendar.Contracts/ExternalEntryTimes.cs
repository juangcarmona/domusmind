namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>
/// The days and hours of an imported entry as the household lives them. A timed entry is an instant and moves to the household's
/// time zone. An all-day entry is a calendar date and stays on it, whatever the zone.
/// </summary>
public sealed record ExternalEntryTimes(DateOnly Date, TimeOnly? Time, DateOnly? EndDate, TimeOnly? EndTime, DateOnly LastDay)
{
    public static ExternalEntryTimes For(DateTime startsAtUtc, DateTime? endsAtUtc, bool isAllDay, string? householdTimeZone)
    {
        if (isAllDay)
        {
            var day = DateOnly.FromDateTime(startsAtUtc);
            var last = LastDayOf(startsAtUtc, endsAtUtc);
            return new(day, null, endsAtUtc is null ? null : last, null, last);
        }

        var zone = householdTimeZone is not null && TimeZoneInfo.TryFindSystemTimeZoneById(householdTimeZone, out var found) ? found : TimeZoneInfo.Utc;
        var start = Local(startsAtUtc);
        var end = endsAtUtc is { } ends ? Local(ends) : (DateTime?)null;
        return new(DateOnly.FromDateTime(start), TimeOnly.FromDateTime(start),
            end is { } date ? DateOnly.FromDateTime(date) : null, end is { } time ? TimeOnly.FromDateTime(time) : null, LastDayOf(start, end));

        DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
    }

    public bool Covers(DateOnly day) => Date <= day && LastDay >= day;

    /// <summary>An entry that ends at midnight takes no part of the day that starts then.</summary>
    private static DateOnly LastDayOf(DateTime start, DateTime? end) =>
        DateOnly.FromDateTime(end is { } until && until > start ? until.AddTicks(-1) : start);
}
