using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Tasks.Enums;

namespace DomusMind.Domain.Tasks.ValueObjects;

public sealed class RoutineSchedule : ValueObject
{
    public RoutineFrequency Frequency { get; }
    public IReadOnlyCollection<DayOfWeek> DaysOfWeek { get; }
    public IReadOnlyCollection<int> DaysOfMonth { get; }
    public int? MonthOfYear { get; }
    /// <summary>Monthly and yearly: also the last day of the month, whichever it is.</summary>
    public bool LastDayOfMonth { get; }
    public TimeOnly? Time { get; }
    public TimeOnly? EndTime { get; }
    public DateOnly? EndDate { get; }

    public RoutineReminder? Reminder { get; }

    internal RoutineSchedule WithReminder(RoutineReminder? reminder)
    {
        if (reminder is not null)
        {
            var lead = reminder.MinutesBefore > 0 && Time.HasValue && !reminder.At.HasValue && !reminder.PreviousDay;
            var fixedTime = reminder.MinutesBefore is null && reminder.At is { } at &&
                (reminder.PreviousDay || Time is null || at < Time);
            if (!lead && !fixedTime)
                throw new InvalidOperationException("Choose another reminder time before the routine starts.");
        }

        return new(Frequency, DaysOfWeek, DaysOfMonth, MonthOfYear, Time, EndTime, LastDayOfMonth, EndDate, reminder);
    }

    internal RoutineSchedule AtTime(TimeOnly? time, TimeOnly? endTime)
    {
        time ??= Time;
        endTime ??= EndTime;
        ValidateTimes(time, endTime);
        return new RoutineSchedule(Frequency, DaysOfWeek, DaysOfMonth, MonthOfYear, time, endTime, LastDayOfMonth, EndDate)
            .WithReminder(Reminder);
    }

    internal RoutineSchedule WithEndDate(DateOnly? endDate) =>
        new(Frequency, DaysOfWeek, DaysOfMonth, MonthOfYear, Time, EndTime, LastDayOfMonth, endDate, Reminder);

    private RoutineSchedule(
        RoutineFrequency frequency,
        IReadOnlyCollection<DayOfWeek> daysOfWeek,
        IReadOnlyCollection<int> daysOfMonth,
        int? monthOfYear,
        TimeOnly? time,
        TimeOnly? endTime,
        bool lastDayOfMonth = false,
        DateOnly? endDate = null,
        RoutineReminder? reminder = null)
    {
        Reminder = reminder;
        EndDate = endDate;
        LastDayOfMonth = lastDayOfMonth;
        Frequency = frequency;
        DaysOfWeek = daysOfWeek;
        DaysOfMonth = daysOfMonth;
        MonthOfYear = monthOfYear;
        Time = time;
        EndTime = endTime;
    }

    private static void ValidateTimes(TimeOnly? time, TimeOnly? endTime)
    {
        if (endTime.HasValue && !time.HasValue)
            throw new InvalidOperationException("End time requires a start time.");

        if (endTime.HasValue && time.HasValue && endTime.Value <= time.Value)
            throw new InvalidOperationException("End time must be after start time.");
    }

    public static RoutineSchedule Daily(TimeOnly? time = null, TimeOnly? endTime = null)
    {
        ValidateTimes(time, endTime);
        return new RoutineSchedule(RoutineFrequency.Daily, Array.Empty<DayOfWeek>(), Array.Empty<int>(), null, time, endTime);
    }

    public static RoutineSchedule Weekly(IEnumerable<DayOfWeek> daysOfWeek, TimeOnly? time = null, TimeOnly? endTime = null)
    {
        var values = daysOfWeek.Distinct().ToArray();
        if (values.Length == 0)
            throw new InvalidOperationException("Weekly routine must define at least one day of week.");

        ValidateTimes(time, endTime);
        return new RoutineSchedule(RoutineFrequency.Weekly, values, Array.Empty<int>(), null, time, endTime);
    }

    public static RoutineSchedule Monthly(IEnumerable<int> daysOfMonth, TimeOnly? time = null, TimeOnly? endTime = null, bool lastDayOfMonth = false)
    {
        var values = daysOfMonth.Distinct().OrderBy(x => x).ToArray();
        if ((values.Length == 0 && !lastDayOfMonth) || values.Any(x => x < 1 || x > 31))
            throw new InvalidOperationException("Monthly routine must define valid day(s) of month.");

        ValidateTimes(time, endTime);
        return new RoutineSchedule(RoutineFrequency.Monthly, Array.Empty<DayOfWeek>(), values, null, time, endTime, lastDayOfMonth);
    }

    public static RoutineSchedule Yearly(int monthOfYear, IEnumerable<int> daysOfMonth, TimeOnly? time = null, TimeOnly? endTime = null, bool lastDayOfMonth = false)
    {
        var values = daysOfMonth.Distinct().OrderBy(x => x).ToArray();

        if (monthOfYear < 1 || monthOfYear > 12)
            throw new InvalidOperationException("Yearly routine must define a valid month.");

        if ((values.Length == 0 && !lastDayOfMonth) || values.Any(x => x < 1 || x > 31))
            throw new InvalidOperationException("Yearly routine must define valid day(s) of month.");

        // 2028 is a leap year, so 29 February is a day that comes.
        if (values.Any(x => x > DateTime.DaysInMonth(2028, monthOfYear)))
            throw new InvalidOperationException("Yearly routine must define days that its month has.");

        ValidateTimes(time, endTime);
        return new RoutineSchedule(RoutineFrequency.Yearly, Array.Empty<DayOfWeek>(), values, monthOfYear, time, endTime, lastDayOfMonth);
    }

    public bool OccursOn(DateOnly date)
    {
        if (date > EndDate) return false;
        return Frequency switch
        {
            RoutineFrequency.Daily => true,
            RoutineFrequency.Weekly => DaysOfWeek.Contains(date.DayOfWeek),
            RoutineFrequency.Monthly => IsDayOfMonth(date),
            RoutineFrequency.Yearly => MonthOfYear == date.Month && IsDayOfMonth(date),
            _ => false
        };
    }

    /// <summary>A schedule that was accepted before, with the rules of its time.</summary>
    internal static RoutineSchedule Restore(RoutineFrequency frequency, IReadOnlyCollection<DayOfWeek> daysOfWeek,
        IReadOnlyCollection<int> daysOfMonth, int? monthOfYear, bool lastDayOfMonth, TimeOnly? time, TimeOnly? endTime) =>
        new(frequency, daysOfWeek, daysOfMonth, monthOfYear, time, endTime, lastDayOfMonth);

    private bool IsDayOfMonth(DateOnly date) =>
        DaysOfMonth.Contains(date.Day) || (LastDayOfMonth && date.Day == DateTime.DaysInMonth(date.Year, date.Month));

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Frequency;
        foreach (var day in DaysOfWeek) yield return day;
        foreach (var day in DaysOfMonth) yield return day;
        yield return MonthOfYear;
        yield return LastDayOfMonth;
        yield return Time;
        yield return EndTime;
        yield return EndDate;
        yield return Reminder;
    }

#pragma warning disable CS8618
    private RoutineSchedule() { }
#pragma warning restore CS8618
}