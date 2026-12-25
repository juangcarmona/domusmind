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

internal static class GetAsset
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/assets/{id:guid}", async (Guid familyId, Guid id,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                return Results.Ok(await queries.Dispatch(new GetAssetQuery(familyId, id, currentUser.UserId.Value), ct));
            }
            catch (AssetsException ex)
            {
                var status = ex.Code switch { AssetsErrorCode.AccessDenied => 403, AssetsErrorCode.NotFound => 404, _ => 500 };
                return Results.Json(new { error = ex.Message }, statusCode: status);
            }
        }).Produces<AssetResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("HouseholdAssets");
    }

    internal sealed record GetAssetQuery(Guid FamilyId, Guid AssetId, Guid RequestedByUserId) : IQuery<AssetResponse>;

internal sealed class GetAssetQueryHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization)
    : IQueryHandler<GetAssetQuery, AssetResponse>
{
    public async Task<AssetResponse> Handle(GetAssetQuery query, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
        var asset = await db.Set<Asset>().AsNoTracking().SingleOrDefaultAsync(x => x.FamilyId == FamilyId.From(query.FamilyId)
            && x.Id == AssetId.From(query.AssetId), cancellationToken)
            ?? throw new AssetsException(AssetsErrorCode.NotFound, "Asset was not found in this household.");
        return AssetAccess.Map(asset);
    }
}

}
