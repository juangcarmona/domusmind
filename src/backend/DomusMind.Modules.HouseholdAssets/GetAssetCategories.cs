using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.HouseholdAssets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.HouseholdAssets;

internal static class GetAssetCategories
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}/assets/categories", async (Guid familyId,
            ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null)
                return Results.Unauthorized();
            try
            {
                return Results.Ok(await queries.Dispatch(new Query(familyId, currentUser.UserId.Value), ct));
            }
            catch (AssetsException ex)
            {
                var status = ex.Code == AssetsErrorCode.AccessDenied ? 403 : 500;
                return Results.Json(new { error = ex.Message }, statusCode: status);
            }
        })
        .Produces<string[]>(StatusCodes.Status200OK).RequireAuthorization()
        .WithTags("HouseholdAssets");
    }

    internal sealed record Query(Guid FamilyId, Guid RequestedByUserId) : IQuery<IReadOnlyList<string>>;

    internal sealed class Handler(IFamilyAuthorizationService authorization) : IQueryHandler<Query, IReadOnlyList<string>>
    {
        public async Task<IReadOnlyList<string>> Handle(Query query, CancellationToken ct)
        {
            if (!await authorization.CanAccessFamilyAsync(query.RequestedByUserId, query.FamilyId, ct))
                throw new AssetsException(AssetsErrorCode.AccessDenied, "Access to this household is denied.");
            return AssetCategories.All;
        }
    }
}
