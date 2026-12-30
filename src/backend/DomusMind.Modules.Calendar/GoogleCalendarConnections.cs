using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Integrations.Google;

namespace DomusMind.Modules.Calendar;

internal sealed class GoogleCalendarConnections(ICommandDispatcher commands) : IGoogleCalendarConnections
{
    internal sealed record Start(Guid FamilyId, Guid MemberId, Guid AccountId, string RedirectUri)
        : ICommand<GoogleCalendarAuthorizationResponse>;

    internal sealed class StartHandler(GoogleCalendarAuthService auth)
        : ICommandHandler<Start, GoogleCalendarAuthorizationResponse>
    {
        public async Task<GoogleCalendarAuthorizationResponse> Handle(Start command, CancellationToken ct)
        {
            var url = await auth.CreateAuthorizationUrlAsync(command.FamilyId, command.MemberId,
                command.AccountId, command.RedirectUri, ct)
                ?? throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Google Calendar is not configured.");
            return new(url);
        }
    }

    public Task<GoogleCalendarAuthorizationResponse> StartAsync(
        Guid familyId, Guid memberId, Guid accountId, string redirectUri, CancellationToken ct) =>
        commands.Dispatch(new Start(familyId, memberId, accountId, redirectUri), ct);

    public Task<ExternalCalendarConnectionDetailResponse> ConnectAsync(
        Guid familyId, Guid memberId, Guid accountId, ConnectGoogleCalendarRequest request, CancellationToken ct) =>
        commands.Dispatch(new ConnectExternalCalendarAccount.Command(familyId, memberId, request.AuthorizationCode,
            request.State, request.RedirectUri, request.AccountDisplayLabel, accountId, ExternalCalendarProvider.Google), ct);
}
