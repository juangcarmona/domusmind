using DomusMind.Domain.Tasks.ValueObjects;

namespace DomusMind.Modules.Tasks;

/// <summary>Parses and formats the ISO due date (yyyy-MM-dd) and due time (HH:mm) of a task.</summary>
internal static class TaskTemporal
{
    private const string DateFormat = "yyyy-MM-dd";
    private const string TimeFormat = "HH:mm";

    public static TaskSchedule ParseTaskSchedule(string? dueDate, string? dueTime)
    {
        if (dueDate is null)
            return TaskSchedule.NoSchedule();

        var parsedDate = ParseDate(dueDate, nameof(dueDate));

        if (dueTime is null)
            return TaskSchedule.WithDueDate(parsedDate);

        var parsedTime = ParseTime(dueTime, nameof(dueTime));
        return TaskSchedule.WithDueDateTime(parsedDate, parsedTime);
    }

    public static (string? DueDate, string? DueTime) FormatTaskSchedule(TaskSchedule schedule)
    {
        var date = schedule.Date.HasValue ? schedule.Date.Value.ToString(DateFormat) : null;
        var time = schedule.Time.HasValue ? schedule.Time.Value.ToString(TimeFormat) : null;
        return (date, time);
    }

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
