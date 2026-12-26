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

internal static class SuggestResponsibilityOwner
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(AreaAccess.Route + "/{id:guid}/suggest-owner", async (Guid id, Guid? familyId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new Query(familyId ?? Guid.Empty, id, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<SuggestResponsibilityOwnerResponse>(StatusCodes.Status200OK).Produces(StatusCodes.Status404NotFound)
          .Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }
    internal sealed record Query(Guid FamilyId, Guid ResponsibilityDomainId, Guid RequestedByUserId) : IQuery<SuggestResponsibilityOwnerResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IHouseholdReader memberReader,
        IFamilyAuthorizationService authorization) : IQueryHandler<Query, SuggestResponsibilityOwnerResponse>
    {
        public async Task<SuggestResponsibilityOwnerResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await AreaAccess.RequireFamily(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
            var familyId = FamilyId.From(query.FamilyId);
            var members = await AreaAccess.Members(memberReader, query.FamilyId, cancellationToken);
            var areas = await db.Areas.AsNoTracking()
                .Where(d => d.FamilyId == familyId)
                .ToListAsync(cancellationToken);
            var areaId = ResponsibilityDomainId.From(query.ResponsibilityDomainId);
            if (!areas.Any(d => d.Id == areaId))
                throw new ResponsibilitiesException(
                    ResponsibilitiesErrorCode.ResponsibilityDomainNotFound, "Responsibility domain not found.");

            var primaryCounts = members.ToDictionary(m => m.Id, _ => 0);
            foreach (var owner in areas.Where(d => d.PrimaryOwnerId.HasValue).Select(d => d.PrimaryOwnerId!.Value.Value))
                primaryCounts[owner] = primaryCounts.GetValueOrDefault(owner) + 1;

            var suggestions = members
                .OrderBy(m => primaryCounts[m.Id])
                .Select(m => new OwnerSuggestion(m.Id, m.Name, primaryCounts[m.Id]))
                .ToList();
            return new SuggestResponsibilityOwnerResponse(query.ResponsibilityDomainId, suggestions);
        }
    }
}
