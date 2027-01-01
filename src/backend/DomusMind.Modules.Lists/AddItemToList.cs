using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class AddItemToList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/shared-lists/{listId:guid}/items", async (Guid listId, AddItemToListRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, request.Name, request.Quantity, request.Note, null, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.Created($"/api/shared-lists/{listId}/items/{response.ItemId}", response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<AddItemToListResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        string Name,
        string? Quantity,
        string? Note,
        Guid? AddedByMemberId,
        Guid RequestedByUserId,
        Guid? ExpectedFamilyId = null) : ICommand<AddItemToListResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, AddItemToListResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<AddItemToListResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new ListException(ListErrorCode.InvalidInput, "Item name is required.");

            var listId = ListId.From(command.ListId);

            var list = await _dbContext.Set<SharedList>()
                .Include(l => l.Items)
                .SingleOrDefaultAsync(l => l.Id == listId, cancellationToken);

            if (list is null)
                throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");

            if (command.ExpectedFamilyId.HasValue &&
                list.FamilyId.Value != command.ExpectedFamilyId.Value)
            {
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");
            }

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, list.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireWriteAsync(list, command.RequestedByUserId, cancellationToken);

            list.RequireActive();

            ListItemName itemName;
            try
            {
                itemName = ListItemName.Create(command.Name);
            }
            catch (ArgumentException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }

            var itemId = ListItemId.New();
            var actor = await _household.FindMemberByAccountAsync(list.FamilyId.Value, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var now = DateTime.UtcNow;

            var item = list.AddItem(itemId, itemName, command.Quantity, command.Note, now, actor.Id);

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new AddItemToListResponse(
                itemId.Value,
                list.Id.Value,
                item.Name.Value,
                item.Checked,
                item.Quantity,
                item.Note,
                item.Order,
                item.Importance,
                item.DueDate,
                item.Reminder,
                item.Repeat, item.CreatedByMemberId);
        }
    }
}
