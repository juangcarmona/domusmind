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

internal static class DetectResponsibilityOverload
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(AreaAccess.Route + "/overload", async (Guid? familyId, int? threshold, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(
                    new Query(familyId ?? Guid.Empty, threshold > 0 ? threshold.Value : 3, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<ResponsibilityOverloadResponse>(StatusCodes.Status200OK)
          .Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }
    internal sealed record Query(Guid FamilyId, int Threshold, Guid RequestedByUserId) : IQuery<ResponsibilityOverloadResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IHouseholdReader memberReader,
        IFamilyAuthorizationService authorization) : IQueryHandler<Query, ResponsibilityOverloadResponse>
    {
        public async Task<ResponsibilityOverloadResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await AreaAccess.RequireFamily(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
            var familyId = FamilyId.From(query.FamilyId);
            var members = await AreaAccess.Members(memberReader, query.FamilyId, cancellationToken);
            var areas = await db.Areas.AsNoTracking()
                .Where(d => d.FamilyId == familyId)
                .ToListAsync(cancellationToken);
            var threshold = query.Threshold > 0 ? query.Threshold : 3;
            var memberAreas = members.ToDictionary(m => m.Id, _ => new List<string>());
            foreach (var area in areas)
            {
                if (area.PrimaryOwnerId is { } owner && memberAreas.TryGetValue(owner.Value, out var primary))
                    primary.Add(area.Name.Value);
                foreach (var id in area.SecondaryOwnerIds)
                    if (memberAreas.TryGetValue(id.Value, out var names) && !names.Contains(area.Name.Value))
                        names.Add(area.Name.Value);
            }

            var overloaded = members
                .Where(m => memberAreas[m.Id].Count > threshold)
                .Select(m => new OverloadedMember(m.Id, m.Name, memberAreas[m.Id].Count, memberAreas[m.Id]))
                .OrderByDescending(o => o.TotalLoad)
                .ToList();
            return new ResponsibilityOverloadResponse(threshold, overloaded);
        }
    }
}
