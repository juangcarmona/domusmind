using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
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

internal static class ToggleListItem
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/shared-lists/{listId:guid}/items/{itemId:guid}/toggle", async (Guid listId, Guid itemId, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct, ToggleListItemRequest? request = null) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, itemId, user.UserId!.Value, request?.Checked), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<ToggleListItemResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        Guid ItemId,
        Guid RequestedByUserId,
        bool? Checked = null) : ICommand<ToggleListItemResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, ToggleListItemResponse>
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

        public async Task<ToggleListItemResponse> Handle(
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
            var item = list.Items.SingleOrDefault(value => value.Id == itemId)
                ?? throw new ListException(ListErrorCode.ItemNotFound, "Item not found in this list.");

            if (command.Checked is null || item.Checked != command.Checked)
            {
                var member = await _household.FindMemberByAccountAsync(list.FamilyId.Value, command.RequestedByUserId, cancellationToken);
                item = list.ToggleItem(itemId, member is null ? null : MemberId.From(member.Id), DateTime.UtcNow);
                await _eventLogWriter.WriteAsync([list], cancellationToken);
                list.ClearDomainEvents();
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            return new ToggleListItemResponse(
                itemId.Value,
                item.Checked,
                list.UncheckedCount);
        }
    }
}
