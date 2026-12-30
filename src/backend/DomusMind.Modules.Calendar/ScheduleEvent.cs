using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Calendar;

internal static class ScheduleEvent
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/events", async (ScheduleEventRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(request.Title, request.FamilyId, request.Date, request.Time,
                    request.EndDate, request.EndTime, request.Description, request.Color, request.ParticipantMemberIds,
                    request.AreaId, user.UserId!.Value, request.Reminders), ct);
                return Results.Created($"/api/events/{response.CalendarEventId}", response);
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<ScheduleEventResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(
        string Title,
        Guid FamilyId,
        string Date,
        string? Time,
        string? EndDate,
        string? EndTime,
        string? Description,
        string? Color,
        IReadOnlyCollection<Guid>? ParticipantMemberIds,
        Guid? AreaId,
        Guid RequestedByUserId = default,
        IReadOnlyCollection<PlanReminder>? Reminders = null)
        : ICommand<ScheduleEventResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, ScheduleEventResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IResponsibilityAreaReader _areas;

        public Handler(
            CalendarDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            IResponsibilityAreaReader areas)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
            _areas = areas;
        }

        public async Task<ScheduleEventResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Title))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "Event title is required.");

            var requestedEndDate = string.IsNullOrWhiteSpace(command.EndDate) ? null : command.EndDate;
            if (requestedEndDate is null && command.EndTime is not null)
                throw new CalendarException(CalendarErrorCode.InvalidInput, "A plan with an end time must have an end date.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            if (command.AreaId is { } area && !await _areas.IsActiveAsync(command.FamilyId, area, cancellationToken))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "The Area is not an active one of this household.");

            var participants = command.ParticipantMemberIds ?? [];
            if (participants.Distinct().Count() != participants.Count)
                throw new CalendarException(CalendarErrorCode.InvalidInput, "Each person takes part once.");
            await _household.RequireParticipantsAsync(command.FamilyId, participants, cancellationToken);
            var creator = await _household.RequirePlannerAsync(command.FamilyId, command.RequestedByUserId, participants, cancellationToken);

            var reminders = command.Reminders ?? [];
            PlanPermissions.RequireAdultForOwnTime(creator, reminders.Any(reminder => reminder.AtItsOwnTime));

            EventTime eventTime;
            try
            {
                eventTime = CalendarTime.ParseEventTime(command.Date, command.Time, requestedEndDate, command.EndTime);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }

            HexColor color;
            try
            {
                color = HexColor.From(command.Color ?? "#3B82F6");
            }
            catch (InvalidOperationException ex)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }

            var id = CalendarEventId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var now = DateTime.UtcNow;
            var areaId = command.AreaId.HasValue
                ? ResponsibilityDomainId.From(command.AreaId.Value)
                : (ResponsibilityDomainId?)null;

            Domain.Calendar.CalendarEvent calendarEvent;
            EventTitle title;
            try
            {
                title = EventTitle.Create(command.Title);
                calendarEvent = Domain.Calendar.CalendarEvent.Create(
                    id, familyId, title, command.Description, eventTime, color, areaId, now, MemberId.From(creator.Id));
                foreach (var reminder in reminders) calendarEvent.AddReminder(reminder.MinutesBefore, reminder.AtItsOwnTime);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }

            foreach (var memberId in participants)
                calendarEvent.AddParticipant(MemberId.From(memberId));

            _dbContext.Set<Domain.Calendar.CalendarEvent>().Add(calendarEvent);

            await _eventLogWriter.WriteAsync([calendarEvent], cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            calendarEvent.ClearDomainEvents();

            var (date, time, endDate, endTime) = CalendarTime.FormatEventTime(eventTime);

            return new ScheduleEventResponse(
                id.Value,
                familyId.Value,
                title.Value,
                date,
                time,
                endDate,
                endTime,
                calendarEvent.Status.ToString(),
                color.Value,
                areaId?.Value,
                now);
        }
    }
}
