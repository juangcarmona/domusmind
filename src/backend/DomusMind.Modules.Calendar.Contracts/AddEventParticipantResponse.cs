namespace DomusMind.Modules.Calendar.Contracts;

public sealed record AddEventParticipantResponse(
    Guid CalendarEventId,
    Guid MemberId);
