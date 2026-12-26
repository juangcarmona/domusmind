using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

internal static class StartOutlookAuthorization
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/outlook/auth-url", async (Guid familyId, Guid memberId, string redirectUri, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try { return Results.Ok(await commands.Dispatch(new Command(familyId, memberId, redirectUri, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<OutlookAuthorizationUrlResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized);

    internal sealed record Command(
        Guid FamilyId,
        Guid MemberId,
        string RedirectUri,
        Guid RequestedByUserId)
        : ICommand<OutlookAuthorizationUrlResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, OutlookAuthorizationUrlResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IExternalCalendarAuthService _authService;

        public Handler(
            CalendarDbContext dbContext,
            IHouseholdReader household,
            IFamilyAuthorizationService authorizationService,
            IExternalCalendarAuthService authService)
        {
            _dbContext = dbContext;
            _household = household;
            _authorizationService = authorizationService;
            _authService = authService;
        }

        public async Task<OutlookAuthorizationUrlResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.RedirectUri))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "OAuth redirect URI is required.");

            if (!await _authorizationService.CanAccessFamilyAsync(
                    command.RequestedByUserId, command.FamilyId, cancellationToken))
            {
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");
            }

            var familyId = FamilyId.From(command.FamilyId);
            var memberId = MemberId.From(command.MemberId);
            var memberBelongsToFamily = await _household.HasMemberAsync(command.FamilyId, command.MemberId, cancellationToken);

            if (!memberBelongsToFamily)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "The requested member does not belong to this family.");

            var authUrl = await _authService.CreateAuthorizationUrlAsync(
                command.FamilyId,
                command.MemberId,
                command.RequestedByUserId,
                command.RedirectUri,
                cancellationToken);

            if (authUrl is null)
                throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Outlook integration is not configured.");

            return new OutlookAuthorizationUrlResponse(authUrl);
        }
    }
}
