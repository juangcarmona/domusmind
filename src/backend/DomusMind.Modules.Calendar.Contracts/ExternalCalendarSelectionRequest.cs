namespace DomusMind.Modules.Calendar.Contracts;

public sealed record ExternalCalendarSelectionRequest(
    string CalendarId,
    string CalendarName,
    bool IsSelected,
    string? ColorHex = null);
