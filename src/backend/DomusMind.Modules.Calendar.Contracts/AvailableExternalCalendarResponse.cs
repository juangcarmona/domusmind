namespace DomusMind.Modules.Calendar.Contracts;

public sealed record AvailableExternalCalendarResponse(
    string CalendarId,
    string CalendarName,
    bool IsDefault,
    bool IsSelected,
    string? ColorHex = null);
