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

internal static class GetResponsibilityVisibility
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(AreaAccess.Route + "/visibility", async (Guid? familyId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new Query(familyId ?? Guid.Empty, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<ResponsibilityVisibilityResponse>(StatusCodes.Status200OK)
          .Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }
    internal sealed record Query(Guid FamilyId, Guid RequestedByUserId) : IQuery<ResponsibilityVisibilityResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IHouseholdReader memberReader,
        IFamilyAuthorizationService authorization) : IQueryHandler<Query, ResponsibilityVisibilityResponse>
    {
        public async Task<ResponsibilityVisibilityResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await AreaAccess.RequireFamily(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
            var familyId = FamilyId.From(query.FamilyId);
            var members = await AreaAccess.Members(memberReader, query.FamilyId, cancellationToken);
            var areas = await db.Areas.AsNoTracking()
                .Where(d => d.FamilyId == familyId)
                .ToListAsync(cancellationToken);
            var views = members
                .OrderBy(m => m.Name)
                .Select(m =>
                {
                    var connections = new List<ResponsibilityConnection>();
                    foreach (var area in areas)
                    {
                        if (area.PrimaryOwnerId?.Value == m.Id)
                            connections.Add(new ResponsibilityConnection(area.Id.Value, area.Name.Value, "PrimaryOwner"));
                        else if (area.SecondaryOwnerIds.Any(s => s.Value == m.Id))
                            connections.Add(new ResponsibilityConnection(area.Id.Value, area.Name.Value, "SecondaryOwner"));
                    }
                    return new MemberResponsibilityView(m.Id, m.Name, connections);
                })
                .ToList();
            return new ResponsibilityVisibilityResponse(views);
        }
    }
}
