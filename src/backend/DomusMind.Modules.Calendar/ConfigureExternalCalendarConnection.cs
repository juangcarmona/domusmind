using DomusMind.Modules.Family.Contracts;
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

internal static class ConfigureExternalCalendarConnection
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/{connectionId:guid}", async (Guid familyId, Guid memberId, Guid connectionId, ConfigureExternalCalendarConnectionRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var selections = request.SelectedCalendars
                    .Select(c => (c.CalendarId, c.CalendarName, c.IsSelected, c.ColorHex))
                    .ToList()
                    .AsReadOnly();
                return Results.Ok(await commands.Dispatch(new Command(familyId, memberId, connectionId, selections,
                    request.ForwardHorizonDays, request.ScheduledRefreshEnabled, request.ScheduledRefreshIntervalMinutes,
                    user.UserId!.Value), ct));
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<ConfigureExternalCalendarConnectionResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Command(
        Guid FamilyId,
        Guid MemberId,
        Guid ConnectionId,
        IReadOnlyCollection<(string CalendarId, string CalendarName, bool IsSelected, string? ColorHex)> SelectedCalendars,
        int ForwardHorizonDays,
        bool ScheduledRefreshEnabled,
        int ScheduledRefreshIntervalMinutes,
        Guid RequestedByUserId)
        : ICommand<ConfigureExternalCalendarConnectionResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, ConfigureExternalCalendarConnectionResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly ILogger<Handler> _logger;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            ILogger<Handler> logger)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
            _logger = logger;
        }

        public async Task<ConfigureExternalCalendarConnectionResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var allowedDays = SyncHorizon.AllowedForwardDays;
            if (!allowedDays.Contains(command.ForwardHorizonDays))
                throw new CalendarException(CalendarErrorCode.InvalidInput,
                    $"ForwardHorizonDays must be one of {string.Join(", ", allowedDays)}.");

            if (command.ScheduledRefreshIntervalMinutes < 15)
                throw new CalendarException(CalendarErrorCode.InvalidInput,
                    "ScheduledRefreshIntervalMinutes must be at least 15.");

            await CalendarSharingOwnership.EnsureOwnerAsync(_authorizationService, _household,
                command.FamilyId, command.MemberId, command.RequestedByUserId, cancellationToken);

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

            var now = DateTime.UtcNow;

            // -----------------------------------------------------------------------
            // Feed merge — always operate on EF-tracked entities in place.
            //
            // Using the aggregate's _feeds collection to add new entities would bypass
            // EF's change tracker and cause DbUpdateConcurrencyException (0-row UPDATE)
            // when the saved rows do not match the tracked snapshots.
            //
            // Rules:
            //   • Existing feed (matched by ProviderCalendarId): update in place.
            //   • New calendar in selections not yet in DB: add via DbSet.
            //   • Feed in DB not present in incoming selections: deselect it.
            // -----------------------------------------------------------------------

            var existingByCalendarId = connection.Feeds
                .ToDictionary(f => f.ProviderCalendarId, StringComparer.OrdinalIgnoreCase);

            var incomingIndex = command.SelectedCalendars
                .ToDictionary(s => s.CalendarId, s => s, StringComparer.OrdinalIgnoreCase);

            int added = 0, updated = 0, deselected = 0;

            // Update in-place or add new.
            foreach (var (calendarId, calendarName, isSelected, colorHex) in command.SelectedCalendars)
            {
                if (existingByCalendarId.TryGetValue(calendarId, out var existing))
                {
                    existing.UpdateSelection(calendarName, isSelected, now, colorHex);
                    updated++;
                }
                else
                {
                    var newFeed = ExternalCalendarFeed.Create(connection.Id, calendarId, calendarName, false, isSelected, now, colorHex);
                    if (connection.Provider == ExternalCalendarProvider.Google)
                        newFeed.SetHouseholdVisibility(true, now);
                    _dbContext.Set<ExternalCalendarFeed>().Add(newFeed);
                    added++;
                }
            }

            // Deselect feeds not mentioned in the incoming selections.
            foreach (var (calId, feed) in existingByCalendarId)
            {
                if (!incomingIndex.ContainsKey(calId) && feed.IsSelected)
                {
                    feed.UpdateSelection(feed.CalendarName, false, now);
                    deselected++;
                }
            }

            int selectedFeedCount = command.SelectedCalendars.Count(s => s.IsSelected);

            _logger.LogInformation(
                "External calendar feeds configured. {Added} added, {Updated} updated, " +
                "{Deselected} deselected, {Selected} selected",
                added, updated, deselected, selectedFeedCount);

            // Apply aggregate-level settings (horizon, refresh schedule, domain event).
            // Feed delta invalidation on horizon change operates only on _feeds, which
            // contains the already-loaded EF entities — consistent with tracked updates above.
            connection.Configure(
                command.ForwardHorizonDays,
                command.ScheduledRefreshEnabled,
                command.ScheduledRefreshIntervalMinutes,
                selectedFeedCount,
                now);

            await _eventLogWriter.WriteAsync([connection], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            connection.ClearDomainEvents();

            return new ConfigureExternalCalendarConnectionResponse(
                connection.Id.Value,
                selectedFeedCount,
                connection.Horizon.ForwardHorizonDays,
                connection.ScheduledRefreshEnabled,
                connection.ScheduledRefreshIntervalMinutes,
                ExternalCalendarConnectionStatusNames.ToStatusString(connection.Status));
        }
    }
}
