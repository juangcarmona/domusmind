using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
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

internal static class SetItemContext
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}/items/{itemId:guid}/context", async (Guid listId, Guid itemId, SetItemContextRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, itemId, request.ItemAreaId, request.TargetMemberId, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<SetItemContextResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        Guid ItemId,
        Guid? ItemAreaId,
        Guid? TargetMemberId,
        Guid RequestedByUserId) : ICommand<SetItemContextResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, SetItemContextResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;

        public Handler(
            ListsDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IResponsibilityAreaReader areas,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _household = household;
            _authorizationService = authorizationService;
            _areas = areas;
        }

        public async Task<SetItemContextResponse> Handle(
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

            if (command.ItemAreaId is { } area && !await _areas.IsActiveAsync(list.FamilyId.Value, area, cancellationToken))
                throw new ListException(ListErrorCode.InvalidInput, "The Area is not an active one of this household.");

            var itemId = ListItemId.From(command.ItemId);

            ListItem item;
            try
            {
                item = list.SetItemContext(itemId, command.ItemAreaId, command.TargetMemberId, DateTime.UtcNow);
            }
            catch (InvalidOperationException)
            {
                throw new ListException(ListErrorCode.ItemNotFound, "Item not found in this list.");
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new SetItemContextResponse(
                item.Id.Value,
                item.ItemAreaId,
                item.TargetMemberId,
                item.UpdatedAtUtc);
        }
    }
}
