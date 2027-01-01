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

internal static class GetListByLinkedEntity
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/shared-lists/by-entity/{entityType}/{entityId:guid}", async (string entityType, Guid entityId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await queries.Dispatch(new Query(entityType, entityId, user.UserId!.Value), ct));
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<GetListByLinkedEntityResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        string EntityType,
        Guid EntityId,
        Guid RequestedByUserId) : IQuery<GetListByLinkedEntityResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, GetListByLinkedEntityResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IFamilyAuthorizationService _authorizationService;

        public Handler(
            ListsDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _household = household;
            _authorizationService = authorizationService;
        }

        public async Task<GetListByLinkedEntityResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var list = await _dbContext.Set<SharedList>()
                .AsNoTracking()
                .Include(l => l.Items)
                .SingleOrDefaultAsync(
                    l => l.LinkedEntityType == query.EntityType && l.LinkedEntityId == query.EntityId,
                    cancellationToken);

            if (list is null)
                throw new ListException(ListErrorCode.ListNotFound, "No shared list is linked to this entity.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, list.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireReadAsync(list, query.RequestedByUserId, cancellationToken);

            return new GetListByLinkedEntityResponse(
                list.Id.Value,
                list.Name.Value,
                list.Kind.Value,
                list.Items.Count,
                list.UncheckedCount);
        }
    }
}
