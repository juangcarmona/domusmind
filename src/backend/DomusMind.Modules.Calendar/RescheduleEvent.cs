using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class RescheduleEvent
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/events/{id:guid}/reschedule", async (Guid id, RescheduleEventRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await commands.Dispatch(new Command(id, request.Date, request.Time, request.EndDate, request.EndTime,
                    request.Title, request.Description, request.Color, user.UserId!.Value), ct));
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<RescheduleEventResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid CalendarEventId,
        string Date,
        string? Time,
        string? EndDate,
        string? EndTime,
        string? Title,
        string? Description,
        string? Color,
        Guid RequestedByUserId)
        : ICommand<RescheduleEventResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, RescheduleEventResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<RescheduleEventResponse> Handle(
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

            Domain.Calendar.ValueObjects.EventTime newTime;
            try
            {
                if (string.IsNullOrWhiteSpace(command.EndDate))
                    throw new CalendarException(CalendarErrorCode.InvalidInput, "A plan must have an end date. Use the same date as the start for single-day events.");

                newTime = CalendarTime.ParseEventTime(command.Date, command.Time, command.EndDate, command.EndTime);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(command.Title) || command.Description is not null)
                {
                    var title = !string.IsNullOrWhiteSpace(command.Title)
                        ? EventTitle.Create(command.Title)
                        : calendarEvent.Title;
                    calendarEvent.Edit(title, command.Description);
                }
                calendarEvent.Reschedule(newTime);
                if (command.Color is not null)
                {
                    calendarEvent.Repaint(HexColor.From(command.Color));
                }
            }
            catch (CalendarEventAlreadyCancelledException ex)
            {
                throw new CalendarException(CalendarErrorCode.EventAlreadyCancelled, ex.Message);
            }
            catch (ArgumentException ex)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }

            await _eventLogWriter.WriteAsync([calendarEvent], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            calendarEvent.ClearDomainEvents();

            var (date, time, endDate, endTime) = CalendarTime.FormatEventTime(newTime);

            return new RescheduleEventResponse(
                command.CalendarEventId,
                calendarEvent.Title.Value,
                date,
                time,
                endDate,
                endTime,
                calendarEvent.Status.ToString(),
                calendarEvent.Color.Value);
        }
    }
}
