using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class GetFamilyLists
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/shared-lists/family/{familyId:guid}", async (Guid familyId, bool? archivedOnly, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value, archivedOnly ?? false), ct));
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<GetFamilyListsResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        Guid FamilyId,
        Guid RequestedByUserId,
        bool ArchivedOnly = false) : IQuery<GetFamilyListsResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, GetFamilyListsResponse>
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

        public async Task<GetFamilyListsResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);

            var visible = await _household.VisibleListsAsync(_dbContext.SharedLists.AsNoTracking(), familyId, query.RequestedByUserId, cancellationToken);
            var summaries = await visible
                .Where(l => l.FamilyId == familyId && l.IsArchived == query.ArchivedOnly)
                .OrderBy(l => l.CreatedAtUtc)
                .Select(l => new ListSummary(
                    l.Id.Value,
                    l.Name.Value,
                    l.Kind.Value,
                    l.AreaId.HasValue ? l.AreaId.Value.Value : (Guid?)null,
                    l.LinkedEntityType == "CalendarEvent" ? l.LinkedEntityId : null,
                    l.Items.Count(item => !item.Checked),
                    l.Items.Count,
                    l.LinkedEntityType,
                    l.LinkedEntityId, l.CreatedByMemberId, l.Visibility == ListVisibility.Private))
                .ToListAsync(cancellationToken);

            return new GetFamilyListsResponse(summaries);
        }
    }
}
