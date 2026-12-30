using DomusMind.Modules.Calendar.Integrations.Google;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Calendar;

internal static class GetExternalCalendarConnectionDetail
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/{connectionId:guid}", async (Guid familyId, Guid memberId, Guid connectionId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, memberId, connectionId, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<ExternalCalendarConnectionDetailResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(
        Guid FamilyId,
        Guid MemberId,
        Guid ConnectionId,
        Guid RequestedByUserId)
        : IQuery<ExternalCalendarConnectionDetailResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, ExternalCalendarConnectionDetailResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IExternalCalendarAuthService _authService;
        private readonly IExternalCalendarProviderClient _providerClient;
        private readonly ILogger<Handler> _logger;
        private readonly GoogleCalendarAuthService? _googleAuth;
        private readonly GoogleCalendarSnapshotClient? _googleClient;

        public Handler(
            CalendarDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            IExternalCalendarAuthService authService,
            IExternalCalendarProviderClient providerClient,
            ILogger<Handler> logger,
            GoogleCalendarAuthService? googleAuth = null, GoogleCalendarSnapshotClient? googleClient = null)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _household = household;
            _authService = authService;
            _providerClient = providerClient;
            _logger = logger;
            _googleAuth = googleAuth;
            _googleClient = googleClient;
        }

        public async Task<ExternalCalendarConnectionDetailResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            await CalendarSharingOwnership.EnsureOwnerAsync(_authorizationService, _household,
                query.FamilyId, query.MemberId, query.RequestedByUserId, cancellationToken);

            var connectionId = ExternalCalendarConnectionId.From(query.ConnectionId);
            var memberId = MemberId.From(query.MemberId);
            var familyId = FamilyId.From(query.FamilyId);

            var connection = await _dbContext
                .Set<ExternalCalendarConnection>()
                .AsNoTracking()
                .Include(c => c.Feeds)
                .FirstOrDefaultAsync(c => c.Id == connectionId && c.MemberId == memberId && c.FamilyId == familyId, cancellationToken);

            if (connection is null || connection.Status == ExternalCalendarConnectionStatus.Disconnected)
                throw new CalendarException(CalendarErrorCode.ConnectionNotFound, "Connection not found.");

            var feedResponses = connection.Feeds.Select(f => new ExternalCalendarFeedResponse(
                f.ProviderCalendarId, f.CalendarName, f.IsSelected,
                f.LastSuccessfulSyncUtc, f.WindowStartUtc, f.WindowEndUtc, f.Id, f.DefaultSharingLabel,
                connection.Provider == ExternalCalendarProvider.Google ? f.ShareWithHousehold == true : null)).ToList();

            var importedEntryCount = await _dbContext
                .Set<ExternalCalendarEntry>()
                .AsNoTracking()
                .CountAsync(e => e.ConnectionId == connection.Id.Value && !e.IsDeleted, cancellationToken);

            // Attempt to refresh available calendars list
            IReadOnlyCollection<AvailableExternalCalendarResponse> availableCalendars = [];
            var google = connection.Provider == ExternalCalendarProvider.Google;
            IExternalCalendarAuthService? auth = google ? _googleAuth : _authService;
            var accessToken = auth is null ? null : await auth.GetAccessTokenAsync(connection.Id.Value, cancellationToken);
            if (accessToken is not null)
            {
                try
                {
                    var providerCalendars = google
                        ? await (_googleClient ?? throw new InvalidOperationException("Google Calendar is not configured."))
                            .GetCalendarsAsync(accessToken, cancellationToken)
                        : await _providerClient.GetCalendarsAsync(accessToken, cancellationToken);
                    var selectedIds = connection.Feeds.Where(f => f.IsSelected).Select(f => f.ProviderCalendarId).ToHashSet();
                    availableCalendars = providerCalendars.Select(c => new AvailableExternalCalendarResponse(
                        c.CalendarId, c.CalendarName, c.IsDefault, selectedIds.Contains(c.CalendarId))).ToList();
                }
                catch (Exception)
                {
                    _logger.LogWarning("Failed to refresh available external calendars.");
                }
            }

            return new ExternalCalendarConnectionDetailResponse(
                connection.Id.Value,
                connection.MemberId.Value,
                ExternalCalendarProviderNames.ToProviderString(connection.Provider),
                ExternalCalendarProviderNames.ToProviderLabel(connection.Provider),
                connection.AccountEmail,
                connection.AccountDisplayLabel,
                connection.TenantId,
                connection.Horizon.ForwardHorizonDays,
                connection.ScheduledRefreshEnabled,
                connection.ScheduledRefreshIntervalMinutes,
                connection.LastSuccessfulSyncUtc,
                connection.LastSyncAttemptUtc,
                connection.LastSyncFailureUtc,
                ExternalCalendarConnectionStatusNames.ToStatusString(connection.Status),
                connection.Status == ExternalCalendarConnectionStatus.Syncing,
                importedEntryCount,
                feedResponses,
                availableCalendars,
                connection.LastErrorCode,
                connection.LastErrorMessage);
        }
    }
}
