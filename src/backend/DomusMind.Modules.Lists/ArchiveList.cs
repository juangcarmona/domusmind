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

internal static class ArchiveList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/shared-lists/{listId:guid}/archive", async (Guid listId, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                await commands.Dispatch(new Command(listId, user.UserId!.Value), ct);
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
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(
        Guid ListId,
        Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler
        : ICommandHandler<Command, bool>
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

        public async Task<bool> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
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

            var actor = await _household.FindMemberByAccountAsync(list.FamilyId.Value, command.RequestedByUserId, cancellationToken);
            if (actor?.CanRemove(list.CreatedByMemberId) != true)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            try
            {
                list.Archive(DateTime.UtcNow);
            }
            catch (InvalidOperationException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
