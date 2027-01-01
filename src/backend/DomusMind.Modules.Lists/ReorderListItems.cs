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

internal static class ReorderListItems
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}/items/order", async (Guid listId, ReorderListItemsRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                await commands.Dispatch(new Command(listId, request.ItemIds, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.NoContent();
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        IReadOnlyList<Guid> ItemIds,
        Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler
        : ICommandHandler<Command, bool>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _household = household;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<bool> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (command.ItemIds is null || command.ItemIds.Count == 0)
                throw new ListException(ListErrorCode.InvalidInput, "Reorder payload cannot be empty.");

            if (command.ItemIds.Distinct().Count() != command.ItemIds.Count)
                throw new ListException(ListErrorCode.InvalidInput, "Duplicate item IDs in reorder payload.");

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

            var orderedIds = command.ItemIds.Select(ListItemId.From).ToList();

            try
            {
                list.ReorderItems(orderedIds, DateTime.UtcNow);
            }
            catch (ArgumentException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new ListException(ListErrorCode.ItemNotFound, ex.Message);
            }

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
