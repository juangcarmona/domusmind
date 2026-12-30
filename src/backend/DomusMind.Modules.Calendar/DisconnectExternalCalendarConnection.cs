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

internal static class DisconnectExternalCalendarConnection
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/{connectionId:guid}", async (Guid familyId, Guid memberId, Guid connectionId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                await commands.Dispatch(new Command(familyId, memberId, connectionId, user.UserId!.Value), ct);
                return Results.NoContent();
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Command(
        Guid FamilyId,
        Guid MemberId,
        Guid ConnectionId,
        Guid RequestedByUserId)
        : ICommand<bool>;

    internal sealed class Handler
        : ICommandHandler<Command, bool>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IExternalCalendarAuthService _authService;
        private readonly ILogger<Handler> _logger;
        private readonly GoogleCalendarAuthService? _googleAuth;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            IExternalCalendarAuthService authService,
            ILogger<Handler> logger,
            GoogleCalendarAuthService? googleAuth = null)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
            _authService = authService;
            _logger = logger;
            _googleAuth = googleAuth;
        }

        public async Task<bool> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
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
                return true;

            var now = DateTime.UtcNow;
            connection.Disconnect(now);

            // Remove imported entries for all feeds
            var feedIds = connection.Feeds.Select(f => f.Id).ToList();
            if (feedIds.Count > 0)
            {
                var entries = await _dbContext
                    .Set<ExternalCalendarEntry>()
                    .Where(e => feedIds.Contains(e.FeedId))
                    .ToListAsync(cancellationToken);

                _dbContext.Set<ExternalCalendarEntry>().RemoveRange(entries);
            }

            await _eventLogWriter.WriteAsync([connection], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            connection.ClearDomainEvents();

            // Revoke stored auth material
            try
            {
                IExternalCalendarAuthService? auth = connection.Provider == ExternalCalendarProvider.Google
                    ? _googleAuth : _authService;
                if (auth is not null)
                    await auth.RevokeAsync(command.ConnectionId, cancellationToken);
            }
            catch (Exception)
            {
                _logger.LogWarning("Failed to revoke external calendar authorization material.");
            }

            return true;
        }
    }
}
