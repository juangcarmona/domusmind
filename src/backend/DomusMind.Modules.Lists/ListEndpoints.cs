using DomusMind.Modules.Lists.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Lists;

internal static class ListEndpoints
{
    internal const string Tag = "Lists";

    internal static IResult Error(ListException error) => Results.Json(new { error = error.Message }, statusCode: error.Code switch
    {
        ListErrorCode.ListNotFound => 404,
        ListErrorCode.ItemNotFound => 404,
        ListErrorCode.AccessDenied => 403,
        ListErrorCode.ListArchived => 409,
        ListErrorCode.InvalidInput => 400,
        _ => 500,
    });
}
