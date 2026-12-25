using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class GetDocumentContentIndex
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents/{documentId:guid}/index",
                async (Guid familyId, Guid documentId, HttpContext http, ICurrentUser user,
                    IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try { return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value, documentId), ct)); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("DocumentsContentIndex")
            .Produces<DocumentContentIndexModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId, Guid DocumentId) : IQuery<DocumentContentIndexModel>;

    internal sealed class Handler(ManageDocumentContentIndex index) : IQueryHandler<Query, DocumentContentIndexModel>
    {
        public Task<DocumentContentIndexModel> Handle(Query query, CancellationToken ct) => index.GetAsync(query, ct);
    }
}
