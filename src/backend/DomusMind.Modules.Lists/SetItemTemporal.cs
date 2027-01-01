using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class SetItemTemporal
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}/items/{itemId:guid}/temporal", async (Guid listId, Guid itemId, SetItemTemporalRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, itemId, request.DueDate, request.Reminder, request.Repeat, user.UserId!.Value, request.ClearDueDate, request.ClearReminder, request.ClearRepeat), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<SetItemTemporalResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        Guid ItemId,
        DateOnly? DueDate,
        DateTimeOffset? Reminder,
        string? Repeat,
        Guid RequestedByUserId,
        bool ClearDueDate = false,
        bool ClearReminder = false,
        bool ClearRepeat = false) : ICommand<SetItemTemporalResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, SetItemTemporalResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IListTimeZoneReader _timeZones;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IListTimeZoneReader timeZones,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _household = household;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _timeZones = timeZones;
        }

        public async Task<SetItemTemporalResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (command.DueDate is null && command.Reminder is null && command.Repeat is null
                && !command.ClearDueDate && !command.ClearReminder && !command.ClearRepeat)
                throw new ListException(ListErrorCode.InvalidInput,
                    "At least one temporal field must be provided or explicitly cleared.");

            var listId = ListId.From(command.ListId);

            var list = await _dbContext.Set<SharedList>()
                .Include(l => l.Items)
                .SingleOrDefaultAsync(l => l.Id == listId, cancellationToken);

            if (list is null)
                throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, list.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireWriteAsync(list, command.RequestedByUserId, cancellationToken);

            list.RequireActive();

            var itemId = ListItemId.From(command.ItemId);
            var now = DateTime.UtcNow;
            var today = await TodayAsync(list.FamilyId.Value, now, cancellationToken);

            ListItem item;
            try
            {
                item = list.SetItemTemporal(
                    itemId, command.DueDate, command.Reminder, command.Repeat, now,
                    command.ClearDueDate, command.ClearReminder, command.ClearRepeat, today);
            }
            catch (InvalidOperationException)
            {
                throw new ListException(ListErrorCode.ItemNotFound, "Item not found in this list.");
            }
            catch (ArgumentException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new SetItemTemporalResponse(
                item.Id.Value,
                item.DueDate,
                item.Reminder,
                item.Repeat,
                item.UpdatedAtUtc);
        }

        private async Task<DateOnly> TodayAsync(Guid familyId, DateTime now, CancellationToken cancellationToken)
        {
            var id = await _timeZones.GetTimeZoneIdAsync(familyId, cancellationToken);
            return DateOnly.FromDateTime(id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)
                ? TimeZoneInfo.ConvertTimeFromUtc(now, zone)
                : now);
        }
    }
}
