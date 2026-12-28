using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ReviewHomeClassification
{
    internal static void MapEndpoints(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/home/classification-offers").RequireAuthorization().WithTags("Homes");
        group.MapGet("/{id:guid}", async (Guid id, ICurrentUser user, [FromServices] IUserFamilyAccessReader households,
                HomeClassificationOffers offers, HttpContext http, CancellationToken ct) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return user.UserId is { } account && await households.GetFamilyIdForUserAsync(account, ct) is { } family
                    && await offers.ReadAsync(family, account, id, ct) is { } review ? Results.Ok(review) : Results.NotFound();
            })
            .Produces<HomeClassificationOffers.Review>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/confirm", (Guid id, ICurrentUser user, [FromServices] IUserFamilyAccessReader households,
                HomeClassificationOffers offers, HttpContext http, CancellationToken ct) =>
            OperationHttp.Run(async () =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return user.UserId is { } account && await households.GetFamilyIdForUserAsync(account, ct) is { } family
                    ? Results.Ok(await offers.ConfirmAsync(family, account, id, ct)) : Results.NotFound();
            }))
            .Produces<HomeClassificationOffers.Review>()
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
    }
}
