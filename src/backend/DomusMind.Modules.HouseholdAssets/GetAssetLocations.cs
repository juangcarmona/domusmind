using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.HouseholdAssets;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.HouseholdAssets;

internal static class GetAssetLocations
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/asset-locations", async (Guid familyId,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                return Results.Ok(await queries.Dispatch(new GetAssetLocationsQuery(familyId, currentUser.UserId.Value), ct));
            }
            catch (AssetsException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: ex.Code == AssetsErrorCode.AccessDenied ? 403 : 500);
            }
        }).Produces<AssetLocationResponse[]>(StatusCodes.Status200OK).RequireAuthorization().WithTags("AssetLocations");
    }

    internal sealed record GetAssetLocationsQuery(Guid FamilyId, Guid RequestedByUserId) : IQuery<IReadOnlyList<AssetLocationResponse>>;

internal sealed class GetAssetLocationsQueryHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization)
    : IQueryHandler<GetAssetLocationsQuery, IReadOnlyList<AssetLocationResponse>>
{
    public async Task<IReadOnlyList<AssetLocationResponse>> Handle(GetAssetLocationsQuery query, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
        var locations = await db.Set<AssetLocation>().AsNoTracking().Where(x => x.FamilyId == FamilyId.From(query.FamilyId))
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(cancellationToken);
        return locations.Select(x => new AssetLocationResponse(x.Id.Value, x.FamilyId.Value, x.Name, x.Address)).ToArray();
    }
}

}
