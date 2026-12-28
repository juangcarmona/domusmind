namespace DomusMind.Modules.Calendar.Contracts;

public sealed record RemoveReminderResponse(
    Guid CalendarEventId,
    int MinutesBefore);
