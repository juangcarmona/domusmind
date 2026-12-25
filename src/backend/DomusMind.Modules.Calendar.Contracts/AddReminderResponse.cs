namespace DomusMind.Modules.Calendar.Contracts;

public sealed record AddReminderResponse(
    Guid CalendarEventId,
    int MinutesBefore);
