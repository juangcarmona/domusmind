using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class GetTelegramDocumentImports
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents/telegram-imports",
                async (Guid familyId, HttpContext http, ICurrentUser user, IQueryDispatcher queries,
                    CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value), ct));
                    }
                    catch (DocumentException error)
                    {
                        return Results.Json(new { code = error.Code }, statusCode: error.Status);
                    }
                })
            .RequireAuthorization()
            .WithTags("TelegramDocumentImports")
            .Produces<TelegramDocumentImportsModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<TelegramDocumentImportsModel>;

    internal sealed class Handler(DocumentAccess documents, IDocumentTelegramImportActivity imports)
        : IQueryHandler<Query, TelegramDocumentImportsModel>
    {
        public async Task<TelegramDocumentImportsModel> Handle(Query query, CancellationToken ct)
        {
            var member = await documents.RequireMemberAsync(query.FamilyId, query.UserId, ct);
            if (!imports.Enabled) return new(false, null, []);
            var botUsername = await imports.GetVerifiedBotUsernameAsync(query.FamilyId, ct);
            var activity = await imports.GetRecentAsync(query.FamilyId, query.UserId, member.Value, ct);
            return new(true, botUsername, activity.Select(item => new TelegramDocumentImportModel(
                item.DocumentId, item.State, item.IndexState, item.CapturedAtUtc)).ToArray());
        }
    }
}
