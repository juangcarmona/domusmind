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
        Guid RequestedByUserId)
        : ICommand<SyncExternalCalendarConnectionResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, SyncExternalCalendarConnectionResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IExternalCalendarAuthService _authService;
        private readonly IExternalCalendarProviderClient _providerClient;
        private readonly IExternalCalendarSyncLeaseService _leaseService;
        private readonly ILogger<Handler> _logger;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IExternalCalendarAuthService authService,
            IExternalCalendarProviderClient providerClient,
            IExternalCalendarSyncLeaseService leaseService,
            ILogger<Handler> logger)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _authService = authService;
            _providerClient = providerClient;
            _leaseService = leaseService;
            _logger = logger;
        }

        public async Task<SyncExternalCalendarConnectionResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            var connectionId = ExternalCalendarConnectionId.From(command.ConnectionId);
            var memberId = MemberId.From(command.MemberId);

            var connection = await _dbContext
                .Set<ExternalCalendarConnection>()
                .Include(c => c.Feeds)
                .FirstOrDefaultAsync(c => c.Id == connectionId && c.MemberId == memberId, cancellationToken);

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

            var accessToken = await _authService.GetAccessTokenAsync(connection.Id.Value, cancellationToken);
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
            feed.RecordSyncWindow(windowStart, windowEnd, now);

            int imported = 0, updated = 0, deleted = 0;
            // A delta cursor does not include unchanged events imported before privacy
            // metadata was stored. Re-read this bounded window without clearing entries.
            var needsPrivacyRecovery = await _dbContext.Set<ExternalCalendarEntry>()
                .AsNoTracking()
                .AnyAsync(e => e.FeedId == feed.Id && !e.IsDeleted && (e.ProviderSensitivity == null || e.ProviderSensitivity.Trim() == "")
                    && e.StartsAtUtc <= windowEnd && (e.EndsAtUtc == null || e.EndsAtUtc >= windowStart),
                    cancellationToken);
            bool useInitialSync = feed.LastDeltaToken is null || needsPrivacyRecovery;
            string syncMode = needsPrivacyRecovery ? "privacy-recovery" : useInitialSync ? "initial" : "delta";

            _logger.LogInformation(
                "Feed sync mode resolved. SyncMode={SyncMode}",
                syncMode);

            IAsyncEnumerable<ExternalCalendarProviderDeltaPage> pages;
            if (useInitialSync)
            {
                pages = _providerClient.GetInitialEventsAsync(
                    accessToken, feed.ProviderCalendarId, windowStart, windowEnd, cancellationToken);
            }
            else
            {
                pages = _providerClient.GetDeltaEventsAsync(
                    accessToken, feed.ProviderCalendarId, feed.LastDeltaToken!, cancellationToken);
            }

            string? lastDeltaToken = null;
            var sawLastPage = false;
            var recoveryEvents = needsPrivacyRecovery ? new List<ExternalCalendarProviderEvent>() : null;
            await foreach (var page in pages.WithCancellation(cancellationToken))
            {
                if (recoveryEvents is not null)
                    recoveryEvents.AddRange(page.Events);
                else
                    foreach (var evt in page.Events)
                    {
                        var (i, u, d) = await ExternalCalendarEntryApplier.ApplyAsync(_dbContext, connection, feed, evt, now, cancellationToken);
                        imported += i;
                        updated += u;
                        deleted += d;
                    }

                if (page.NextDeltaToken is not null)
                    lastDeltaToken = page.NextDeltaToken;
                sawLastPage |= page.IsLastPage;
            }

            if (needsPrivacyRecovery && (!sawLastPage || lastDeltaToken is null))
                throw new InvalidOperationException("Privacy recovery did not complete with a new cursor.");

            // A failed recovery must not save a partial provider response.
            if (recoveryEvents is not null)
                foreach (var evt in recoveryEvents)
                {
                    var (i, u, d) = await ExternalCalendarEntryApplier.ApplyAsync(_dbContext, connection, feed, evt, now, cancellationToken);
                    imported += i;
                    updated += u;
                    deleted += d;
                }

            if (lastDeltaToken is not null)
                feed.RecordDeltaToken(lastDeltaToken, now);

            feed.RecordSuccessfulSync(now);
            return (imported, updated, deleted, syncMode);
        }
    }
}
