using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Family;

internal static class FamilyEndpointErrors
{
    internal static IResult Result(FamilyException error) => error.Code switch
    {
        FamilyErrorCode.FamilyNotFound or FamilyErrorCode.MemberNotFound => Results.NotFound(new { error = error.Message }),
        FamilyErrorCode.AccessDenied => Results.Json(new { error = error.Message }, statusCode: StatusCodes.Status403Forbidden),
        FamilyErrorCode.MemberAlreadyExists or FamilyErrorCode.FamilyAlreadyExists => Results.Conflict(new { error = error.Message }),
        FamilyErrorCode.TimeZoneAlreadyConfigured =>
            Results.Conflict(new { code = "household_time_zone_changed", error = error.Message }),
        FamilyErrorCode.PetConversionRestricted =>
            Results.BadRequest(new { code = "pet_conversion_restricted", error = error.Message }),
        FamilyErrorCode.InvalidInput => Results.BadRequest(new { error = error.Message }),
        _ => Results.Json(new { error = error.Message }, statusCode: StatusCodes.Status500InternalServerError),
    };
}
