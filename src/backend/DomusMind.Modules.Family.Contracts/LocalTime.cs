namespace DomusMind.Modules.Family.Contracts;

/// <summary>The clock of a household across the changes of summer and winter time.</summary>
public static class LocalTime
{
    public static DateTime At(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);

    /// <summary>The instant of a local time: the first one when the clock shows it twice, and null when it skips it.</summary>
    public static DateTime? ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local)) return null;
        return zone.IsAmbiguousTime(local)
            ? new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max()).UtcDateTime
            : TimeZoneInfo.ConvertTimeToUtc(local, zone);
    }

    /// <summary>The next instant at which the clock shows a time. One that a clock change skips happens an hour later.</summary>
    public static DateTime Next(DateTime afterUtc, TimeOnly time, TimeZoneInfo zone)
    {
        for (var date = DateOnly.FromDateTime(At(afterUtc, zone)); ; date = date.AddDays(1))
            if ((ToUtc(date, time, zone) ?? ToUtc(date, time.AddHours(1), zone)) is { } at && at > afterUtc) return at;
    }
}
