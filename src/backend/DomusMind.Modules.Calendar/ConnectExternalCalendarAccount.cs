using DomusMind.Modules.Calendar.Integrations.Google;
using Npgsql;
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

internal static class ConnectExternalCalendarAccount
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/outlook", async (Guid familyId, Guid memberId, ConnectOutlookAccountRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var result = await commands.Dispatch(new Command(familyId, memberId, request.AuthorizationCode, request.State,
                    request.RedirectUri, request.AccountDisplayLabel, user.UserId!.Value), ct);
                return Results.Created($"api/families/{familyId}/members/{memberId}/external-calendar-connections/{result.ConnectionId}", result);
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<ExternalCalendarConnectionDetailResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal static void MapGoogleEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/google",
            async (Guid familyId, Guid memberId, ConnectGoogleCalendarRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                try
                {
                    var result = await commands.Dispatch(new Command(familyId, memberId, request.AuthorizationCode, request.State,
                        request.RedirectUri, request.AccountDisplayLabel, user.UserId!.Value, ExternalCalendarProvider.Google), ct);
                    return Results.Created($"/api/families/{familyId}/members/{memberId}/external-calendar-connections/{result.ConnectionId}", result);
                }
                catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
            })
            .RequireAuthorization()
            .WithTags(CalendarEndpoints.ExternalCalendarConnections)
            .Produces<ExternalCalendarConnectionDetailResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status503ServiceUnavailable);

    internal sealed record Command(
        Guid FamilyId,
        Guid MemberId,
        string AuthorizationCode,
        string State,
        string RedirectUri,
        string? AccountDisplayLabel,
        Guid RequestedByUserId,
        ExternalCalendarProvider Provider = ExternalCalendarProvider.Microsoft)
        : ICommand<ExternalCalendarConnectionDetailResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, ExternalCalendarConnectionDetailResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IExternalCalendarAuthService _authService;
        private readonly IExternalCalendarProviderClient _providerClient;
        private readonly ILogger<Handler> _logger;
        private readonly GoogleCalendarAuthService? _googleAuth;
        private readonly GoogleCalendarSnapshotClient? _googleClient;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            IExternalCalendarAuthService authService,
            IExternalCalendarProviderClient providerClient,
            ILogger<Handler> logger,
            GoogleCalendarAuthService? googleAuth = null,
            GoogleCalendarSnapshotClient? googleClient = null)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
            _authService = authService;
            _providerClient = providerClient;
            _logger = logger;
            _googleAuth = googleAuth;
            _googleClient = googleClient;
        }

        public async Task<ExternalCalendarConnectionDetailResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.AuthorizationCode))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "Authorization code is required.");

            if (string.IsNullOrWhiteSpace(command.State))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "OAuth state is required.");

            if (string.IsNullOrWhiteSpace(command.RedirectUri))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "Redirect URI is required.");

            await CalendarSharingOwnership.EnsureOwnerAsync(_authorizationService, _household,
                command.FamilyId, command.MemberId, command.RequestedByUserId, cancellationToken);

            var google = command.Provider == ExternalCalendarProvider.Google;
            var auth = google
                ? _googleAuth ?? throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Google Calendar is not configured.")
                : _authService;
            ExternalCalendarProviderAccount providerAccount;
            try
            {
                providerAccount = await auth.ExchangeAuthorizationCodeAsync(
                    command.AuthorizationCode,
                    command.State,
                    command.FamilyId,
                    command.MemberId,
                    command.RequestedByUserId,
                    command.RedirectUri,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not (CalendarException or OperationCanceledException))
            {
                _logger.LogWarning(
                    "OAuth code exchange failed for member {MemberId} with error type {ErrorType}",
                    command.MemberId,
                    ex.GetType().Name);
                throw new CalendarException(CalendarErrorCode.ProviderAuthFailed, "Authorization code exchange failed.");
            }

            // Reusing the same provider account for the same member is a reconnect.
            // It replaces credentials while preserving the connection, feeds and imported entries.
            var memberId = MemberId.From(command.MemberId);
            var existing = await _dbContext
                .Set<ExternalCalendarConnection>()
                .Include(c => c.Feeds)
                .FirstOrDefaultAsync(c =>
                    c.Provider == command.Provider &&
                    c.ProviderAccountId == providerAccount.ProviderAccountId &&
                    c.Status != ExternalCalendarConnectionStatus.Disconnected,
                    cancellationToken);

            if (existing is not null &&
                (existing.FamilyId != FamilyId.From(command.FamilyId) || existing.MemberId != memberId))
                throw new CalendarException(CalendarErrorCode.ConnectionAlreadyExists,
                    "An active connection for this provider account already exists.");

            string? accessToken;
            try
            {
                var familyId = FamilyId.From(command.FamilyId);
                var now = DateTime.UtcNow;

                var isReconnect = existing is not null;
                var connection = existing ?? ExternalCalendarConnection.Connect(
                    ExternalCalendarConnectionId.New(),
                    familyId,
                    memberId,
                    command.Provider,
                    providerAccount.ProviderAccountId,
                    providerAccount.AccountEmail,
                    command.AccountDisplayLabel,
                    providerAccount.TenantId,
                    now);

                if (!isReconnect)
                    _dbContext.Set<ExternalCalendarConnection>().Add(connection);

                // Write auth material into shadow properties before the initial persistence call.
                // Without this the token cache is not persisted and every subsequent
                // GetAccessTokenAsync call immediately returns null.
                _dbContext.SetExternalCalendarConnectionAuthMaterial(
                    connection,
                    providerAccount.EncryptedRefreshToken,
                    providerAccount.GrantedScopes);

                if (!isReconnect)
                {
                    await _eventLogWriter.WriteAsync([connection], cancellationToken);
                    connection.ClearDomainEvents();
                }
                else
                {
                    connection.Reauthorize(now);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }

                _logger.LogInformation(
                    "External calendar connection {ConnectionId} {Operation} for member {MemberId}.",
                    connection.Id.Value, isReconnect ? "reconnected" : "created", command.MemberId);

                // Discover available calendars using a fresh access token
                accessToken = await auth.GetAccessTokenAsync(connection.Id.Value, cancellationToken);
                IReadOnlyCollection<ExternalCalendarProviderCalendar> availableCalendars = [];

                if (accessToken is not null)
                {
                    try
                    {
                        availableCalendars = google
                            ? await (_googleClient ?? throw new InvalidOperationException("Google Calendar is not configured."))
                                .GetCalendarsAsync(accessToken, cancellationToken)
                            : await _providerClient.GetCalendarsAsync(accessToken, cancellationToken);
                        foreach (var cal in availableCalendars)
                        {
                            var isSelected = connection.Feeds.Any(feed => feed.ProviderCalendarId == cal.CalendarId && feed.IsSelected);
                            connection.AddOrUpdateFeed(cal.CalendarId, cal.CalendarName, cal.IsDefault, isSelected, now);
                        }
                        await _dbContext.SaveChangesAsync(cancellationToken);

                        _logger.LogInformation(
                            "Discovered {CalendarCount} provider calendar(s) for connection {ConnectionId}",
                            availableCalendars.Count, connection.Id.Value);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning("Calendar discovery failed for connection {ConnectionId}, continuing without feed list", connection.Id.Value);
                    }
                }
                else
                {
                    _logger.LogWarning(
                        "Could not acquire access token immediately after connection {ConnectionId} was created — calendar discovery skipped",
                        connection.Id.Value);
                }

                var feedResponses = connection.Feeds.Select(f => new ExternalCalendarFeedResponse(
                    f.ProviderCalendarId, f.CalendarName, f.IsSelected,
                    f.LastSuccessfulSyncUtc, f.WindowStartUtc, f.WindowEndUtc, f.Id, f.DefaultSharingLabel,
                connection.Provider == ExternalCalendarProvider.Google ? f.ShareWithHousehold == true : null)).ToList();

                var availableResponses = availableCalendars.Select(c => new AvailableExternalCalendarResponse(
                    c.CalendarId, c.CalendarName, c.IsDefault, false)).ToList();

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
                    false,
                    0,
                    feedResponses,
                    availableResponses,
                    connection.LastErrorCode,
                    connection.LastErrorMessage);
            }
            catch (CalendarException)
            {
                throw;
            }
            catch (DbUpdateException ex) when (google && ex.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_external_calendar_active_google_account" })
            {
                throw new CalendarException(CalendarErrorCode.ConnectionAlreadyExists,
                    "An active connection for this provider account already exists.");
            }
            catch (Exception ex) when (ex is not (CalendarException or OperationCanceledException))
            {
                _logger.LogError("Failed to persist external calendar connection for member {MemberId}", command.MemberId);
                throw new CalendarException(CalendarErrorCode.ProviderApiError, "Failed to complete connection setup.");
            }
        }
    }
}
