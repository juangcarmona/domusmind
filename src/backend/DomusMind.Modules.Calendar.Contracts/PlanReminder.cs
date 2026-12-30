namespace DomusMind.Modules.Calendar.Contracts;

/// <summary>A reminder of a Plan. An adult may send it at its own time even in the quiet hours of the household.</summary>
public sealed record PlanReminder(int MinutesBefore, bool AtItsOwnTime = false);

/// <summary>When a reminder falls and when it is sent, in the time of the household (yyyy-MM-ddTHH:mm).</summary>
public sealed record ReminderTime(int MinutesBefore, string FallsAt, bool InQuietHours, string SentAt);

public sealed record ReminderTimesResponse(string QuietHoursStart, string QuietHoursEnd, IReadOnlyCollection<ReminderTime> Reminders);

public sealed record SetReminderRequest(bool AtItsOwnTime);
