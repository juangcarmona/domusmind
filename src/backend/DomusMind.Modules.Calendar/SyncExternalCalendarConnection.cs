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

internal static class SyncExternalCalendarConnection
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/{connectionId:guid}/sync", async (Guid familyId, Guid memberId, Guid connectionId, SyncExternalCalendarConnectionRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try { return Results.Ok(await commands.Dispatch(new Command(familyId, memberId, connectionId, request.Reason, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<SyncExternalCalendarConnectionResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid FamilyId,
        Guid MemberId,
        Guid ConnectionId,
        string Reason,
        Guid RequestedByUserId,
        bool IsScheduled = false)
        : ICommand<SyncExternalCalendarConnectionResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, SyncExternalCalendarConnectionResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IExternalCalendarAuthService _authService;
        private readonly IExternalCalendarProviderClient _providerClient;
        private readonly IExternalCalendarSyncLeaseService _leaseService;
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
            IExternalCalendarSyncLeaseService leaseService,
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
            _leaseService = leaseService;
            _logger = logger;
            _googleAuth = googleAuth;
            _googleClient = googleClient;
        }

        public async Task<SyncExternalCalendarConnectionResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (!command.IsScheduled)
                await CalendarSharingOwnership.EnsureOwnerAsync(_authorizationService, _household,
                    command.FamilyId, command.MemberId, command.RequestedByUserId, cancellationToken);
            else if (command.RequestedByUserId != Guid.Empty ||
                !await _household.HasMemberAsync(command.FamilyId, command.MemberId, cancellationToken))
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Scheduled synchronization requires a member of this household.");

            var connectionId = ExternalCalendarConnectionId.From(command.ConnectionId);
            var memberId = MemberId.From(command.MemberId);
            var familyId = FamilyId.From(command.FamilyId);

            var connection = await _dbContext
                .Set<ExternalCalendarConnection>()
                .Include(c => c.Feeds)
                .FirstOrDefaultAsync(c => c.Id == connectionId && c.MemberId == memberId && c.FamilyId == familyId, cancellationToken);

            if (connection is null)
                throw new CalendarException(CalendarErrorCode.ConnectionNotFound, "Connection not found.");

            if (connection.Status == ExternalCalendarConnectionStatus.Disconnected)
                throw new CalendarException(CalendarErrorCode.ConnectionNotFound, "Connection has been disconnected.");

            // Acquire lease
            var leaseId = await _leaseService.TryAcquireAsync(command.ConnectionId, cancellationToken);
            if (leaseId is null)
                throw new CalendarException(CalendarErrorCode.ConnectionSyncInProgress,
                    "Sync is already in progress for this connection.");

            _logger.LogInformation("External calendar sync started.");

            Exception? syncException = null;
            try
            {
                return await ExecuteSyncAsync(connection, leaseId.Value, command, cancellationToken);
            }
            catch (CalendarException ex) when (ex.Code == CalendarErrorCode.ConnectionAuthExpired)
            {
                // The connection already says that the person has to connect the account again.
                syncException = ex;
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                syncException = ex;

                // Ensure the connection never remains in "syncing" after an exception path.
                var failedAt = DateTime.UtcNow;
                connection.RecordSyncFailure(
                    "sync_unhandled_exception",
                    "Sync failed due to an unexpected error.",
                    false,
                    failedAt);

                try
                {
                    await _eventLogWriter.WriteAsync([connection], cancellationToken);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    connection.ClearDomainEvents();
                }
                catch (Exception persistenceEx) when (persistenceEx is not OperationCanceledException)
                {
                    _logger.LogError(
                        "Failed to persist terminal failed external calendar sync state.");
                }

                _logger.LogError("External calendar sync failed.");

                throw;
            }
            finally
            {
                try
                {
                    await _leaseService.ReleaseAsync(command.ConnectionId, leaseId.Value, cancellationToken);
                }
                catch (Exception releaseEx) when (releaseEx is not OperationCanceledException)
                {
                    _logger.LogError(
                        "Failed to release an external calendar sync lease.");

                    // If there is no primary sync exception, propagate lease release failure.
                    if (syncException is null)
                        throw;
                }
            }
        }

        private async Task<SyncExternalCalendarConnectionResponse> ExecuteSyncAsync(
            ExternalCalendarConnection connection,
            Guid leaseId,
            Command command,
            CancellationToken cancellationToken)
        {
            _ = leaseId;
            var now = DateTime.UtcNow;
            connection.MarkSyncing(now);
            await _dbContext.SaveChangesAsync(cancellationToken);

            var auth = connection.Provider == ExternalCalendarProvider.Google
                ? _googleAuth ?? throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Google Calendar is not configured.")
                : _authService;
            var accessToken = await auth.GetAccessTokenAsync(connection.Id.Value, cancellationToken);
            if (accessToken is null)
            {
                connection.RecordSyncFailure("auth_expired", "Access token could not be refreshed.", true, DateTime.UtcNow);
                await _eventLogWriter.WriteAsync([connection], cancellationToken);
                await _dbContext.SaveChangesAsync(cancellationToken);
                connection.ClearDomainEvents();
                throw new CalendarException(CalendarErrorCode.ConnectionAuthExpired,
                    "Provider token expired. Please reconnect the account.");
            }

            var selectedFeeds = connection.GetSelectedFeeds();
            _logger.LogInformation(
                "Sync selected feeds resolved. SelectedFeedCount={SelectedFeedCount}",
                selectedFeeds.Count);

            int totalImported = 0, totalUpdated = 0, totalDeleted = 0;
            int syncedFeedCount = 0;
            int failedFeedCount = 0;

            foreach (var feed in selectedFeeds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    _logger.LogInformation(
                        "Feed sync started.");

                    var (imported, updated, deleted, syncMode) = await SyncFeedAsync(
                        connection, feed, accessToken, now, cancellationToken);

                    totalImported += imported;
                    totalUpdated += updated;
                    totalDeleted += deleted;
                    syncedFeedCount++;

                    _logger.LogInformation(
                        "Feed sync completed. SyncMode={SyncMode}, Imported={Imported}, Updated={Updated}, Deleted={Deleted}",
                        syncMode,
                        imported,
                        updated,
                        deleted);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    failedFeedCount++;
                    _logger.LogWarning(
                        "Feed sync failed.");
                }
            }

            var completedAt = DateTime.UtcNow;

            bool hasSelectedFeeds = selectedFeeds.Count > 0;
            bool allFeedsFailed = hasSelectedFeeds && syncedFeedCount == 0;
            bool partialFeedFailure = hasSelectedFeeds && syncedFeedCount > 0 && failedFeedCount > 0;

            if (allFeedsFailed)
            {
                _logger.LogWarning(
                    "All selected external calendar feeds failed to sync.");
                connection.RecordSyncFailure("sync_all_feeds_failed", "All selected calendar feeds failed to sync.", false, completedAt);
            }
            else if (partialFeedFailure)
            {
                connection.RecordSyncPartialFailure(
                    totalImported,
                    totalUpdated,
                    totalDeleted,
                    "sync_partial_failure",
                    "One or more selected calendar feeds failed to sync.",
                    completedAt);
            }
            else
            {
                connection.RecordSyncSuccess(totalImported, totalUpdated, totalDeleted, completedAt);
            }

            await _eventLogWriter.WriteAsync([connection], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            connection.ClearDomainEvents();

            _logger.LogInformation(
                "External calendar sync completed. Outcome={Outcome}, SelectedFeedCount={SelectedFeedCount}, SyncedFeedCount={SyncedFeedCount}, FailedFeedCount={FailedFeedCount}, Imported={Imported}, Updated={Updated}, Deleted={Deleted}",
                ExternalCalendarConnectionStatusNames.ToStatusString(connection.Status),
                selectedFeeds.Count,
                syncedFeedCount,
                failedFeedCount,
                totalImported,
                totalUpdated,
                totalDeleted);

            return new SyncExternalCalendarConnectionResponse(
                connection.Id.Value,
                selectedFeeds.Count,
                syncedFeedCount,
                totalImported,
                totalUpdated,
                totalDeleted,
                ExternalCalendarConnectionStatusNames.ToStatusString(connection.Status),
                connection.LastSuccessfulSyncUtc);
        }

        private async Task<(int Imported, int Updated, int Deleted, string SyncMode)> SyncFeedAsync(
            ExternalCalendarConnection connection,
            ExternalCalendarFeed feed,
            string accessToken,
            DateTime now,
            CancellationToken cancellationToken)
        {
            var windowStart = connection.Horizon.ComputeWindowStart(now);
            var windowEnd = connection.Horizon.ComputeWindowEnd(now);
            int imported = 0, updated = 0, deleted = 0;
            // A delta cursor does not include unchanged events imported before privacy
            // metadata was stored. Re-read this bounded window without clearing entries.
            string[] knownSensitivity = ["normal", "personal", "private", "confidential"];
            var needsPrivacyRecovery = await _dbContext.Set<ExternalCalendarEntry>()
                .AsNoTracking()
                .AnyAsync(e => e.FeedId == feed.Id && !e.IsDeleted &&
                    (e.ProviderSensitivity == null || !knownSensitivity.Contains(e.ProviderSensitivity.Trim().ToLower()))
                    && e.StartsAtUtc < windowEnd &&
                    ((e.EndsAtUtc == null || e.EndsAtUtc <= e.StartsAtUtc)
                        ? e.StartsAtUtc >= windowStart : e.EndsAtUtc > windowStart),
                    cancellationToken);
            // The provider reports changes only inside the dates of the last full load, so a window that falls behind is loaded again.
            var windowFellBehind = feed.WindowEndUtc is not { } loadedUntil || windowEnd - loadedUntil > TimeSpan.FromDays(1);
            var snapshotOnly = connection.Provider == ExternalCalendarProvider.Google;
            bool useInitialSync = snapshotOnly || feed.LastDeltaToken is null || needsPrivacyRecovery || windowFellBehind;
            string syncMode = needsPrivacyRecovery ? "privacy-recovery" : useInitialSync ? "initial" : "delta";

            _logger.LogInformation(
                "Feed sync mode resolved. SyncMode={SyncMode}",
                syncMode);

            (List<ExternalCalendarProviderEvent> Events, string? Cursor) result;
            try
            {
                var pages = snapshotOnly
                    ? (_googleClient ?? throw new CalendarException(CalendarErrorCode.ProviderNotConfigured, "Google Calendar is not configured."))
                        .GetEventsAsync(accessToken, feed.ProviderCalendarId, windowStart, windowEnd, cancellationToken)
                    : useInitialSync
                    ? _providerClient.GetInitialEventsAsync(accessToken, feed.ProviderCalendarId, windowStart, windowEnd, cancellationToken)
                    : _providerClient.GetDeltaEventsAsync(accessToken, feed.ProviderCalendarId, feed.LastDeltaToken!, cancellationToken);
                result = await ReadCompletePagesAsync(pages, cancellationToken, requiresCursor: !snapshotOnly);
            }
            catch (HttpRequestException ex) when (!useInitialSync && ex.StatusCode == System.Net.HttpStatusCode.Gone)
            {
                // An expired Graph cursor requires a fresh bounded load. Do not clear the
                // existing rows or change the old cursor until the provider finishes.
                syncMode = "cursor-recovery";
                result = await ReadCompletePagesAsync(_providerClient.GetInitialEventsAsync(
                    accessToken, feed.ProviderCalendarId, windowStart, windowEnd, cancellationToken), cancellationToken);
            }

            foreach (var evt in result.Events)
            {
                var (i, u, d) = await ExternalCalendarEntryApplier.ApplyAsync(_dbContext, connection, feed, evt, now, cancellationToken);
                imported += i;
                updated += u;
                deleted += d;
            }
            if (useInitialSync || syncMode == "cursor-recovery")
            {
                // A completed bounded snapshot is authoritative for this window. Keep
                // missing rows and their sharing choices, but stop projecting them.
                var observedIds = result.Events.Select(e => e.ExternalEventId).ToHashSet(StringComparer.Ordinal);
                var retained = await _dbContext.Set<ExternalCalendarEntry>()
                    .Where(e => e.FeedId == feed.Id && !e.IsDeleted && e.StartsAtUtc < windowEnd &&
                        ((e.EndsAtUtc == null || e.EndsAtUtc <= e.StartsAtUtc)
                            ? e.StartsAtUtc >= windowStart : e.EndsAtUtc > windowStart))
                    .ToListAsync(cancellationToken);
                foreach (var entry in retained.Where(e => !observedIds.Contains(e.ExternalEventId)))
                {
                    entry.IsDeleted = true;
                    entry.UpdatedAtUtc = now;
                    deleted++;
                }

                feed.RecordSyncWindow(windowStart, windowEnd, now);
            }

            if (result.Cursor is { } cursor)
                feed.RecordDeltaToken(cursor, now);

            feed.RecordSuccessfulSync(now);
            return (imported, updated, deleted, syncMode);
        }

        private static async Task<(List<ExternalCalendarProviderEvent> Events, string? Cursor)> ReadCompletePagesAsync(
            IAsyncEnumerable<ExternalCalendarProviderDeltaPage> pages, CancellationToken cancellationToken,
            bool requiresCursor = true)
        {
            var events = new List<ExternalCalendarProviderEvent>();
            string? cursor = null;
            var sawLastPage = false;
            await foreach (var page in pages.WithCancellation(cancellationToken))
            {
                events.AddRange(page.Events);
                if (page.NextDeltaToken is not null) cursor = page.NextDeltaToken;
                sawLastPage |= page.IsLastPage;
            }
            if (!sawLastPage || (requiresCursor && string.IsNullOrWhiteSpace(cursor)))
                throw new InvalidOperationException("Calendar synchronization did not complete.");
            return (events, cursor);
        }
    }
}
