namespace DomusMind.Modules.Calendar.Contracts;

public sealed record GoogleCalendarAuthorizationResponse(string AuthorizationUrl);

public sealed record ConnectGoogleCalendarRequest(
    string AuthorizationCode, string State, string RedirectUri, string? AccountDisplayLabel);

public interface IGoogleCalendarConnections
{
    Task<GoogleCalendarAuthorizationResponse> StartAsync(
        Guid familyId, Guid memberId, Guid accountId, string redirectUri, CancellationToken ct);

    Task<ExternalCalendarConnectionDetailResponse> ConnectAsync(
        Guid familyId, Guid memberId, Guid accountId, ConnectGoogleCalendarRequest request, CancellationToken ct);
}
