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

internal static class GetResponsibilityBalance
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(AreaAccess.Route + "/balance", async (Guid? familyId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new Query(familyId ?? Guid.Empty, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<ResponsibilityBalanceResponse>(StatusCodes.Status200OK)
          .Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }
    internal sealed record Query(Guid FamilyId, Guid RequestedByUserId) : IQuery<ResponsibilityBalanceResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IHouseholdReader memberReader,
        IFamilyAuthorizationService authorization) : IQueryHandler<Query, ResponsibilityBalanceResponse>
    {
        public async Task<ResponsibilityBalanceResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await AreaAccess.RequireFamily(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
            var familyId = FamilyId.From(query.FamilyId);
            var members = await AreaAccess.Members(memberReader, query.FamilyId, cancellationToken);
            var areas = await db.Areas.AsNoTracking()
                .Where(d => d.FamilyId == familyId)
                .ToListAsync(cancellationToken);
            var primary = members.ToDictionary(m => m.Id, _ => 0);
            var secondary = members.ToDictionary(m => m.Id, _ => 0);
            foreach (var area in areas)
            {
                if (area.PrimaryOwnerId is { } owner && primary.ContainsKey(owner.Value))
                    primary[owner.Value]++;
                foreach (var id in area.SecondaryOwnerIds)
                    if (secondary.ContainsKey(id.Value))
                        secondary[id.Value]++;
            }

            var loads = members
                .OrderBy(m => m.Name)
                .Select(m => new MemberResponsibilityLoad(
                    m.Id, m.Name, primary[m.Id], secondary[m.Id], primary[m.Id] + secondary[m.Id]))
                .ToList();
            return new ResponsibilityBalanceResponse(loads);
        }
    }
}
