namespace DomusMind.Modules.Calendar.Contracts;

public sealed record CancelEventResponse(
    Guid CalendarEventId,
    string Status);
