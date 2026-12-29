namespace DomusMind.Application.Temporal;

/// <summary>
/// The days of a list-item repeat, the same for every view of the Agenda.
/// Repeat format: "Daily" | "Weekly:0,1,2" | "Monthly" | "Yearly"
/// Day-of-week encoding: 0=Sunday … 6=Saturday (matches .NET DayOfWeek cast to int).
/// </summary>
public static class RepeatExpansion
{
    /// <summary>
    /// The days within [windowStart, windowEnd] on which the repeat falls. <paramref name="startsOn"/> is its first day, and gives
    /// the day of the month and the date of the year. A shorter month uses its last day.
    /// </summary>
    public static IEnumerable<DateOnly> GetFireDates(string? repeat, DateOnly startsOn, DateOnly windowStart, DateOnly windowEnd)
    {
        if (repeat is null) yield break;

        var parts = repeat.Split(':', 2);
        var weekDays = parts.Length == 1 ? [] : parts[1].Split(',')
            .Select(value => int.TryParse(value.Trim(), out var day) ? day : -1).ToHashSet();
        var first = Math.Max(startsOn.DayNumber, windowStart.DayNumber);
        for (var number = first; number <= windowEnd.DayNumber; number++)
        {
            var day = DateOnly.FromDayNumber(number);
            if (Falls(parts[0], weekDays, startsOn, day)) yield return day;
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

    private static bool Falls(string frequency, HashSet<int> weekDays, DateOnly startsOn, DateOnly day) => frequency switch
    {
        "Daily" => true,
        "Weekly" => weekDays.Contains((int)day.DayOfWeek),
        "Monthly" => IsSameDayOfMonth(startsOn, day),
        "Yearly" => day.Month == startsOn.Month && IsSameDayOfMonth(startsOn, day),
        _ => false,
    };

    private static bool IsSameDayOfMonth(DateOnly startsOn, DateOnly day) =>
        day.Day == Math.Min(startsOn.Day, DateTime.DaysInMonth(day.Year, day.Month));
}
