namespace DomusMind.Modules.Calendar.Contracts;

public sealed record CalendarSharingRequest(string Mode, string? Label);

public sealed record CalendarEntrySharingResponse(Guid ConnectionId, string Mode, string? Label);
