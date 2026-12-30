using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Integrations.Google;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Calendar;

internal static class StartGoogleCalendarAuthorization
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/google/auth-url",
            async (Guid familyId, Guid memberId, string? redirectUri, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                try { return Results.Ok(await commands.Dispatch(new Command(familyId, memberId, user.UserId!.Value, redirectUri ?? ""), ct)); }
                catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
            })
            .RequireAuthorization()
            .WithTags(CalendarEndpoints.ExternalCalendarConnections)
            .Produces<GoogleCalendarAuthorizationResponse>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status503ServiceUnavailable);

    internal sealed record Command(Guid FamilyId, Guid MemberId, Guid AccountId, string RedirectUri)
        : ICommand<GoogleCalendarAuthorizationResponse>;

    internal sealed class Handler(GoogleCalendarAuthService auth)
        : ICommandHandler<Command, GoogleCalendarAuthorizationResponse>
    {
        public async Task<GoogleCalendarAuthorizationResponse> Handle(Command command, CancellationToken ct)
        {
            var url = await auth.CreateAuthorizationUrlAsync(command.FamilyId, command.MemberId,
                command.AccountId, command.RedirectUri, ct)
                ?? throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Google Calendar is not configured.");
            return new(url);
        }
    }
}
