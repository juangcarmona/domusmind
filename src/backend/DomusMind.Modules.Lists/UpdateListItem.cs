using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class UpdateListItem
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}/items/{itemId:guid}", async (Guid listId, Guid itemId, UpdateListItemRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, itemId, request.Name, request.Quantity, request.Note, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<UpdateListItemResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        Guid ItemId,
        string Name,
        string? Quantity,
        string? Note,
        Guid RequestedByUserId) : ICommand<UpdateListItemResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, UpdateListItemResponse>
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

        public async Task<UpdateListItemResponse> Handle(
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

            var member = await _household.FindMemberByAccountAsync(list.FamilyId.Value, command.RequestedByUserId, cancellationToken);
            var itemId = ListItemId.From(command.ItemId);
            ListItem item;
            try
            {
                item = list.UpdateItem(itemId, itemName, command.Quantity, command.Note, DateTime.UtcNow,
                    member is null ? null : MemberId.From(member.Id));
            }
            catch (InvalidOperationException)
            {
                throw new ListException(ListErrorCode.ItemNotFound, "Item not found in this list.");
            }

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new UpdateListItemResponse(
                item.Id.Value,
                item.Name.Value,
                item.Quantity,
                item.Note,
                item.UpdatedAtUtc,
                item.Importance,
                item.DueDate,
                item.Reminder,
                item.Repeat);
        }
    }
}
