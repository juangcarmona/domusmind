using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class CreateLinkedListForEvent
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/shared-lists/linked/calendar-event/{eventId:guid}", async (Guid eventId, CreateLinkedListForEventRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(eventId, request.FamilyId, request.Name, user.UserId!.Value), ct);
                return Results.Created($"/api/shared-lists/{response.ListId}", response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<CreateListResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(
        Guid CalendarEventId,
        Guid FamilyId,
        string? Name,
        Guid RequestedByUserId) : ICommand<CreateListResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, CreateListResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly ICalendarPlanReader _plans;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            ICalendarPlanReader plans)
        {
            _plans = plans;
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<CreateListResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var calendarEvent = await _plans.FindAnyAsync(command.CalendarEventId, cancellationToken);

            if (calendarEvent is null)
                throw new ListException(ListErrorCode.InvalidInput, "Calendar event not found.");

            if (calendarEvent.FamilyId != command.FamilyId)
                throw new ListException(ListErrorCode.AccessDenied, "Calendar event does not belong to this family.");

            var listName = string.IsNullOrWhiteSpace(command.Name)
                ? $"{calendarEvent.Title} checklist"
                : command.Name;

            ListName name;
            try
            {
                name = ListName.Create(listName);
            }
            catch (ArgumentException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }

            var id = ListId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var kind = ListKind.Create("General");
            var actor = await _household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var now = DateTime.UtcNow;

            var list = SharedList.Create(
                id, familyId, name, kind,
                areaId: null,
                linkedEntityType: "CalendarEvent",
                linkedEntityId: command.CalendarEventId,
                createdAtUtc: now, actor.Id);

            _dbContext.Set<SharedList>().Add(list);
            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new CreateListResponse(
                list.Id.Value, list.FamilyId.Value, list.Name.Value, list.Kind.Value,
                list.AreaId?.Value, list.LinkedEntityId, list.CreatedAtUtc, list.CreatedByMemberId);
        }
    }
}
