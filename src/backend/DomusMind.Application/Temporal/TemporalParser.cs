
namespace DomusMind.Application.Temporal;

/// <summary>
/// Parses and formats ISO temporal strings for use in application commands and responses.
/// Domain stores: LocalDate → YYYY-MM-DD, LocalTime → HH:mm.
/// Formatting is a UI concern; this layer only validates and round-trips ISO values.
/// </summary>
internal static class TemporalParser
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm";

    // ── Task due date and time ─────────────────────────────────────────────────

    public static (string? DueDate, string? DueTime) FormatTaskSchedule(DateOnly? date, TimeOnly? time)
        => (date?.ToString(DateFormat), time?.ToString(TimeFormat));

    // ── Private helpers ────────────────────────────────────────────────────────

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
