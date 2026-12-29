namespace DomusMind.Application.Temporal;

/// <summary>
/// The days of a list-item repeat, the same for every view of the Agenda.
/// Repeat format: "Daily" | "Weekly:0,1,2" | "Monthly" | "Yearly". The last two can end in ":last", the last day of the month, or
/// in ":skip", only that day. They are the answers of a person about a day that does not come every time. Without an answer, a
/// shorter month uses its last day.
/// Day-of-week encoding: 0=Sunday … 6=Saturday (matches .NET DayOfWeek cast to int).
/// </summary>
public static class RepeatExpansion
{
    /// <summary>
    /// The days within [windowStart, windowEnd] on which the repeat falls. <paramref name="startsOn"/> is its first day, and gives
    /// the day of the month and the date of the year.
    /// </summary>
    public static IEnumerable<DateOnly> GetFireDates(string? repeat, DateOnly startsOn, DateOnly windowStart, DateOnly windowEnd)
    {
        if (repeat is null) yield break;

        var parts = repeat.Split(':', 2);
        var shortMonth = parts.Length == 2 ? parts[1] : "";
        var weekDays = parts.Length == 1 ? [] : parts[1].Split(',')
            .Select(value => int.TryParse(value.Trim(), out var day) ? day : -1).ToHashSet();
        var first = Math.Max(startsOn.DayNumber, windowStart.DayNumber);
        for (var number = first; number <= windowEnd.DayNumber; number++)
        {
            var day = DateOnly.FromDayNumber(number);
            if (Falls(parts[0], weekDays, shortMonth, startsOn, day)) yield return day;
        }
    }

    /// <summary>
    /// The days within [windowStart, windowEnd] on which an item appears without a time: its due date and its repeat. The day of
    /// its reminder is left out, because the item already appears then at the time of the reminder.
    /// </summary>
    public static IEnumerable<DateOnly> GetUntimedDays(
        DateOnly? dueDate, DateOnly? reminderDay, string? repeat, DateOnly startsOn, DateOnly windowStart, DateOnly windowEnd) =>
        GetFireDates(repeat, startsOn, windowStart, windowEnd)
            .Concat(dueDate >= windowStart && dueDate <= windowEnd ? [dueDate.Value] : [])
            .Where(day => day != reminderDay).Distinct().Order();

    public static bool FiresInWindow(string? repeat, DateOnly startsOn, DateOnly windowStart, DateOnly windowEnd) =>
        GetFireDates(repeat, startsOn, windowStart, windowEnd).Any();

    public static bool FiresOn(string? repeat, DateOnly startsOn, DateOnly day) => FiresInWindow(repeat, startsOn, day, day);

    private static bool Falls(string frequency, HashSet<int> weekDays, string shortMonth, DateOnly startsOn, DateOnly day) => frequency switch
    {
        "Daily" => true,
        "Weekly" => weekDays.Contains((int)day.DayOfWeek),
        "Monthly" => IsSameDayOfMonth(shortMonth, startsOn, day),
        "Yearly" => day.Month == startsOn.Month && IsSameDayOfMonth(shortMonth, startsOn, day),
        _ => false,
    };

    private static bool IsSameDayOfMonth(string shortMonth, DateOnly startsOn, DateOnly day)
    {
        var lastDay = DateTime.DaysInMonth(day.Year, day.Month);
        return day.Day == shortMonth switch
        {
            "last" => lastDay,
            "skip" => startsOn.Day,
            _ => Math.Min(startsOn.Day, lastDay),
        };
    }

    /// <summary>The repeat without an answer that its first day does not need, because that day comes every time.</summary>
    public static string? WithoutUnusedAnswer(string? repeat, DateOnly startsOn)
    {
        var frequency = Frequency(repeat);
        var comesEveryTime = frequency == "Monthly" ? startsOn.Day <= 28 : startsOn is not { Month: 2, Day: 29 };
        return frequency is "Monthly" or "Yearly" && comesEveryTime ? frequency : repeat;
    }

    /// <summary>The part of the repeat that says how often: "Daily", "Weekly", "Monthly" or "Yearly".</summary>
    public static string? Frequency(string? repeat) => repeat?.Split(':', 2)[0];
}
