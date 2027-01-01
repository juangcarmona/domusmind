using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal static class TelegramHistoryEndpoints
{
    internal static void Map(IEndpointRouteBuilder routes)
    {
        const string path = "/api/families/{familyId:guid}/telegram/history";
        routes.MapGet(path, async (Guid familyId, ICurrentUser user, TelegramMemberHistory history, HttpContext http, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            if (user.UserId is not { } actor) return Results.Unauthorized();
            try
            {
                var view = await history.ReadAsync(familyId, actor, ct);
                return view is null ? Results.NotFound() : Results.Ok(view);
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
        })
        .Produces<TelegramMemberHistory.View>().Produces(401).Produces(403).Produces(404)
        .RequireAuthorization().WithTags("Telegram");

        routes.MapDelete(path + "/{pairingId:guid}/{generation:long}", async (Guid familyId, Guid pairingId, long generation,
            ICurrentUser user, TelegramMemberHistory history, CancellationToken ct) =>
        {
            if (user.UserId is not { } actor) return Results.Unauthorized();
            try
            {
                return await history.DeleteAsync(familyId, actor, pairingId, generation, ct)
                    ? Results.NoContent() : Results.NotFound();
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
        })
        .Produces(204).Produces(401).Produces(403).Produces(404)
        .RequireAuthorization().WithTags("Telegram");
    }
}
