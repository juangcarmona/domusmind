using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.ConfigureAssistantProviders;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Inbox;

internal static class GetInboxInterpreter
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/inbox/interpreter", async (Guid familyId, ICurrentUser user,
            IQueryDispatcher queries, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await queries.Dispatch(
                    new GetAssistantProviderRouteQuery(familyId, user.UserId!.Value), ct));
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
        })
        .RequireAuthorization()
        .WithTags("Inbox");
}
