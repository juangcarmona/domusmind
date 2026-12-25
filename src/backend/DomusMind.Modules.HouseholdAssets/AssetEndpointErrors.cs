using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.HouseholdAssets;

internal static class AssetEndpointErrors
{
    internal static IResult Result(AssetsException error) => Results.Json(new { error = error.Message }, statusCode: error.Code switch
    {
        AssetsErrorCode.AccessDenied => 403,
        AssetsErrorCode.NotFound => 404,
        AssetsErrorCode.InvalidInput => 400,
        AssetsErrorCode.Conflict => 409,
        _ => 500,
    });
}
