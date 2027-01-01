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

internal static class RemoveListItem
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete("/api/shared-lists/{listId:guid}/items/{itemId:guid}", async (Guid listId, Guid itemId, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                await commands.Dispatch(new Command(listId, itemId, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.NoContent();
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        Guid ItemId,
        Guid RequestedByUserId) : ICommand<RemovedListItem>;

    internal sealed class Handler
        : ICommandHandler<Command, RemovedListItem>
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

        public async Task<RemovedListItem> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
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
            var actor = await _household.FindMemberByAccountAsync(list.FamilyId.Value, command.RequestedByUserId, cancellationToken);
            var item = list.Items.SingleOrDefault(entry => entry.Id == itemId)
                ?? throw new ListException(ListErrorCode.ItemNotFound, "Item not found in this list.");
            if (actor?.CanRemove(item.CreatedByMemberId) != true)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var removed = list.RemoveItem(itemId, DateTime.UtcNow);
            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new(removed.Id.Value, removed.Name.Value, removed.Quantity, removed.Note, removed.Order, removed.Checked,
                removed.Importance, removed.DueDate, removed.Reminder, removed.Repeat, removed.RepeatSetOn, removed.ItemAreaId, removed.TargetMemberId, removed.CreatedByMemberId);
        }
    }
}
