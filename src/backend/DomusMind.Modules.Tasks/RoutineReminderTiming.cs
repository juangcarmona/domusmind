using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Tasks;

internal static class RoutineReminderTiming
{
    internal static async Task ValidateExceptionAsync(DomusMind.Domain.Tasks.Routine routine, DateOnly today, IHouseholdReader household, CancellationToken ct)
    {
        routine.ValidateQuietHoursException(today);
        if (routine.Schedule.Reminder is not { AtItsOwnTime: true, OwnTimeDate: { } date } reminder) return;
        var quiet = (await household.GetSettingsAsync(routine.FamilyId.Value, ct))?.QuietHours ?? QuietHours.Default;
        var effective = routine.EffectiveDate(date);
        var period = routine.OccurrencesOn(effective).Single(item => item.Original == date).Period;
        var (falls, _) = Calculate(effective, period.Schedule.Time, reminder, quiet, date);
        if (!quiet.Contains(TimeOnly.FromDateTime(falls)))
            throw new InvalidOperationException("The selected time is outside quiet hours.");
    }

    internal static (DateTime FallsAt, DateTime SentAt) Calculate(DateOnly date, TimeOnly? start, RoutineReminder reminder, QuietHours quiet, DateOnly? original = null)
    {
        var falls = reminder.MinutesBefore is { } minutes
            ? ReminderTiming.FallsAt(date, start, minutes)
            : date.AddDays(reminder.PreviousDay ? -1 : 0).ToDateTime(reminder.At!.Value);
        var sent = ReminderTiming.SentAt(start is { } time ? date.ToDateTime(time) : null, falls, quiet, reminder.OverridesQuietHoursOn(original ?? date));
        // For an untimed routine the reference is the activity, even when the
        // requested clock time is on the previous morning.
        if (start is null && sent != falls)
        {
            // Midnight starts the activity day but the sending margin is on the evening before it.
            var quietDate = quiet.Start == TimeOnly.MinValue ? date : date.AddDays(-1);
            sent = ReminderTiming.BeforeQuietHoursOn(quietDate, quiet);
        }
        return (falls, sent);
    }
}
