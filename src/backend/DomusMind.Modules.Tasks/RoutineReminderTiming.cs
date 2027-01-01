using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Tasks;

internal static class RoutineReminderTiming
{
    internal static (DateTime FallsAt, DateTime SentAt) Calculate(DateOnly date, TimeOnly? start, RoutineReminder reminder, QuietHours quiet)
    {
        var falls = reminder.MinutesBefore is { } minutes
            ? ReminderTiming.FallsAt(date, start, minutes)
            : date.AddDays(reminder.PreviousDay ? -1 : 0).ToDateTime(reminder.At!.Value);
        var sent = ReminderTiming.SentAt(start is { } time ? date.ToDateTime(time) : null, falls, quiet, reminder.AtItsOwnTime);
        // An untimed routine has no known start. Even a late-night choice on its day
        // belongs to the preceding evening, before the household goes quiet.
        if (start is null && sent != falls && sent.Date == date.ToDateTime(TimeOnly.MinValue))
            sent = sent.AddDays(-1);
        return (falls, sent);
    }
}
