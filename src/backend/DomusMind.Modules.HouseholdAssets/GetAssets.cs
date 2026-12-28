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

internal static class GetAssets
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/assets", async (Guid familyId, bool? archived,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                return Results.Ok(await queries.Dispatch(new GetAssetsQuery(familyId, currentUser.UserId.Value, archived), ct));
            }
            catch (AssetsException ex)
            {
                return Results.Json(new { error = ex.Message }, statusCode: ex.Code == AssetsErrorCode.AccessDenied ? 403 : 500);
            }
        }).Produces<AssetResponse[]>(StatusCodes.Status200OK).RequireAuthorization().WithTags("HouseholdAssets");
    }

    internal sealed record GetAssetsQuery(Guid FamilyId, Guid RequestedByUserId, bool? Archived = null) : IQuery<IReadOnlyList<AssetResponse>>;

internal sealed class GetAssetsQueryHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization)
    : IQueryHandler<GetAssetsQuery, IReadOnlyList<AssetResponse>>
{
    public async Task<IReadOnlyList<AssetResponse>> Handle(GetAssetsQuery query, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, query.RequestedByUserId, query.FamilyId, cancellationToken);
        var assets = db.Set<Asset>().AsNoTracking().Where(x => x.FamilyId == FamilyId.From(query.FamilyId));
        if (query.Archived is { } archived) assets = assets.Where(x => x.IsArchived == archived);
        return (await assets.OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(cancellationToken)).Select(AssetAccess.Map).ToArray();
    }
}

}
