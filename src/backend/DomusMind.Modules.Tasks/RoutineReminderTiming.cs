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
        var sent = ReminderTiming.SentAt(start is { } time ? date.ToDateTime(time) : null, falls, quiet, reminder.OverridesQuietHoursOn(date));
        // For an untimed routine the reference is the activity, even when the
        // requested clock time is on the previous morning.
        if (start is null && sent != falls)
            sent = ReminderTiming.BeforeQuietHoursOn(date.AddDays(-1), quiet);
        return (falls, sent);
    }
}
