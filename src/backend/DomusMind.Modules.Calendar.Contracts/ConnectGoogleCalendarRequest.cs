namespace DomusMind.Modules.Calendar.Contracts;

public sealed record GoogleCalendarAuthorizationResponse(string AuthorizationUrl);

public sealed record ConnectGoogleCalendarRequest(
    string AuthorizationCode, string State, string RedirectUri, string? AccountDisplayLabel);
