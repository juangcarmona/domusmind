namespace DomusMind.Modules.Calendar.Contracts;

public sealed record RemoveEventParticipantResponse(
    Guid CalendarEventId,
    Guid MemberId);
