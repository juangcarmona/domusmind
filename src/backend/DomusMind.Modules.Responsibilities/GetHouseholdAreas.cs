using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Responsibilities;

internal static class GetHouseholdAreas
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(AreaAccess.Route, async (Guid? familyId, bool? archivedOnly, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new Query(familyId ?? Guid.Empty, currentUser.UserId.Value, archivedOnly ?? false), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<HouseholdAreasResponse>(StatusCodes.Status200OK)
          .Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }
    internal sealed record Query(Guid FamilyId, Guid RequestedByUserId, bool ArchivedOnly = false) : IQuery<HouseholdAreasResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IHouseholdReader memberReader,
        IFamilyAuthorizationService authorization) : IQueryHandler<Query, HouseholdAreasResponse>
    {
        public async Task<HouseholdAreasResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await AreaAccess.RequireFamily(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
            var familyId = FamilyId.From(query.FamilyId);
            var members = await AreaAccess.Members(memberReader, query.FamilyId, cancellationToken);
            var areas = await db.Areas.AsNoTracking()
                .Where(d => d.FamilyId == familyId && d.IsArchived == query.ArchivedOnly)
                .ToListAsync(cancellationToken);
            var memberNameById = members.ToDictionary(m => m.Id, m => m.DisplayName);
            var items = areas
                .OrderBy(d => d.Name.Value)
                .Select(d => new HouseholdAreaItem(
                    d.Id.Value,
                    d.Name.Value,
                    d.Color.Value,
                    d.PrimaryOwnerId?.Value,
                    d.PrimaryOwnerId.HasValue && memberNameById.TryGetValue(d.PrimaryOwnerId.Value.Value, out var name)
                        ? name
                        : null,
                    d.SecondaryOwnerIds.Select(s => s.Value).ToList(),
                    d.IsArchived, d.CreatedByMemberId))
                .ToList();
            return new HouseholdAreasResponse(items);
        }
    }
}
