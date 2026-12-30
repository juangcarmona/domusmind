using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class CancelEvent
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/events/{id:guid}/cancel", async (Guid id, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try { return Results.Ok(await commands.Dispatch(new Command(id, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<CancelEventResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid CalendarEventId,
        Guid RequestedByUserId)
        : ICommand<CancelEventResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, CancelEventResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<CancelEventResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var calendarEvent = await _dbContext
                .Set<Domain.Calendar.CalendarEvent>()
                .SingleOrDefaultAsync(
                    e => e.Id == CalendarEventId.From(command.CalendarEventId),
                    cancellationToken);

            if (calendarEvent is null)
                throw new CalendarException(CalendarErrorCode.EventNotFound, "Event was not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, calendarEvent.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireMayChangeAsync(calendarEvent, command.RequestedByUserId, cancellationToken);

            try
            {
                calendarEvent.Cancel();
            }
            catch (CalendarEventAlreadyCancelledException ex)
            {
                throw new CalendarException(CalendarErrorCode.EventAlreadyCancelled, ex.Message);
            }

            await _eventLogWriter.WriteAsync([calendarEvent], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            calendarEvent.ClearDomainEvents();

            return new CancelEventResponse(command.CalendarEventId, calendarEvent.Status.ToString());
        }
    }
}
