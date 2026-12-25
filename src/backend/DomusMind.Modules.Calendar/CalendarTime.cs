using DomusMind.Domain.Calendar.ValueObjects;

namespace DomusMind.Modules.Calendar;

/// <summary>Parses and formats the ISO date and time strings Calendar accepts and returns (yyyy-MM-dd and HH:mm).</summary>
internal static class CalendarTime
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm";

    public static EventTime ParseEventTime(string date, string? time, string? endDate, string? endTime)
    {
        var parsedDate = ParseDate(date, nameof(date));

        if (time is null)
        {
            // Date-only: either a single day or a multi-day range (no time component).
            if (endDate is not null)
                return EventTime.DayRange(parsedDate, ParseDate(endDate, nameof(endDate)));
            return EventTime.Day(parsedDate);
        }

        var parsedTime = ParseTime(time, nameof(time));

        if (endDate is null)
            return EventTime.Moment(parsedDate, parsedTime);

        var parsedEndDate = ParseDate(endDate, nameof(endDate));
        var parsedEndTime = endTime is not null
            ? ParseTime(endTime, nameof(endTime))
            : throw new ArgumentException("EndTime is required when EndDate is provided.", nameof(endTime));

        return EventTime.Range(parsedDate, parsedTime, parsedEndDate, parsedEndTime);
    }

    public static (string Date, string? Time, string? EndDate, string? EndTime) FormatEventTime(EventTime eventTime) => (
        eventTime.Date.ToString(DateFormat),
        eventTime.Time?.ToString(TimeFormat),
        eventTime.EndDate?.ToString(DateFormat),
        eventTime.EndTime?.ToString(TimeFormat));

    private static DateOnly ParseDate(string value, string paramName)
    {
        if (!DateOnly.TryParseExact(value, DateFormat, out var result))
            throw new FormatException($"'{paramName}' must be a valid date in YYYY-MM-DD format. Got: '{value}'.");
        return result;
    }

    private static TimeOnly ParseTime(string value, string paramName)
    {
        if (!TimeOnly.TryParseExact(value, TimeFormat, out var result))
            throw new FormatException($"'{paramName}' must be a valid time in HH:mm format. Got: '{value}'.");
        return result;
    }
}
