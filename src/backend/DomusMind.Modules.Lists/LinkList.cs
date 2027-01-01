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

internal static class LinkList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}/link", async (Guid listId, LinkListRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, request.LinkedEntityType, request.LinkedEntityId, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<LinkListResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        string LinkedEntityType,
        Guid LinkedEntityId,
        Guid RequestedByUserId) : ICommand<LinkListResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, LinkListResponse>
    {
        private const string SupportedEntityType = "CalendarEvent";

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

        public async Task<LinkListResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (command.LinkedEntityType != SupportedEntityType)
                throw new ListException(
                    ListErrorCode.InvalidInput,
                    $"Entity type '{command.LinkedEntityType}' is not supported. Only '{SupportedEntityType}' is allowed.");

            var listId = ListId.From(command.ListId);

            var list = await _dbContext.Set<SharedList>()
                .SingleOrDefaultAsync(l => l.Id == listId, cancellationToken);

            if (list is null)
                throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, list.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireWriteAsync(list, command.RequestedByUserId, cancellationToken);

            list.RequireActive();

            list.LinkToEntity(command.LinkedEntityType, command.LinkedEntityId, DateTime.UtcNow);

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new LinkListResponse(list.Id.Value, command.LinkedEntityType, command.LinkedEntityId);
        }
    }
}
