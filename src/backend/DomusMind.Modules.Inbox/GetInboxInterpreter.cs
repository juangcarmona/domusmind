using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Chats.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Inbox;

internal static class GetInboxInterpreter
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/inbox/interpreter", async (Guid familyId, ICurrentUser user,
            [Microsoft.AspNetCore.Mvc.FromServices] IAssistantProviderRouteReader routes, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await routes.GetAsync(familyId, user.UserId!.Value, ct));
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
        })
        .RequireAuthorization()
        .WithTags("Inbox");
}
