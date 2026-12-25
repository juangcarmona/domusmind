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

internal static class SyncMemberExternalCalendarConnections
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/sync", async (Guid familyId, Guid memberId, SyncMemberExternalCalendarConnectionsRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try { return Results.Ok(await commands.Dispatch(new Command(familyId, memberId, request.Reason, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<SyncMemberExternalCalendarConnectionsResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(
        Guid FamilyId,
        Guid MemberId,
        string Reason,
        Guid RequestedByUserId)
        : ICommand<SyncMemberExternalCalendarConnectionsResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, SyncMemberExternalCalendarConnectionsResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IExternalCalendarSyncLeaseService _leaseService;
        private readonly ICommandDispatcher _commandDispatcher;
        private readonly ILogger<Handler> _logger;

        public Handler(
            CalendarDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IExternalCalendarSyncLeaseService leaseService,
            ICommandDispatcher commandDispatcher,
            ILogger<Handler> logger)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _leaseService = leaseService;
            _commandDispatcher = commandDispatcher;
            _logger = logger;
        }

        public async Task<SyncMemberExternalCalendarConnectionsResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            var memberId = MemberId.From(command.MemberId);

            var connections = await _dbContext
                .Set<ExternalCalendarConnection>()
                .AsNoTracking()
                .Where(c => c.MemberId == memberId &&
                            c.Status != ExternalCalendarConnectionStatus.Disconnected)
                .Select(c => c.Id.Value)
                .ToListAsync(cancellationToken);

            int accepted = 0, skipped = 0;

            foreach (var connectionId in connections)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var syncCommand = new SyncExternalCalendarConnection.Command(
                        command.FamilyId, command.MemberId, connectionId, command.Reason, command.RequestedByUserId);

                    await _commandDispatcher.Dispatch(syncCommand, cancellationToken);
                    accepted++;
                }
                catch (CalendarException ex) when (ex.Code == CalendarErrorCode.ConnectionSyncInProgress)
                {
                    skipped++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning("External calendar sync failed.");
                    skipped++;
                }
            }

            return new SyncMemberExternalCalendarConnectionsResponse(
                command.MemberId,
                connections.Count,
                accepted,
                skipped,
                "completed");
        }
    }
}
