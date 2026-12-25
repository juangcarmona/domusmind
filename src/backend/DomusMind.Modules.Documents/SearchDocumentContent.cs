using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class SearchDocumentContent
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/documents/search/content",
                async (Guid familyId, SearchDocumentContentRequest request, HttpContext http, ICurrentUser user,
                    IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await queries.Dispatch(new Request(familyId, user.UserId!.Value,
                            request.Query, request.Mode), ct));
                    }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("DocumentsContentIndex")
            .Produces<DocumentContentSearchModel>(StatusCodes.Status200OK);

    internal sealed record Request(Guid FamilyId, Guid UserId, string Query, string Mode)
        : IQuery<DocumentContentSearchModel>;

    internal sealed class Handler(DocumentContentSearch search) : IQueryHandler<Request, DocumentContentSearchModel>
    {
        public Task<DocumentContentSearchModel> Handle(Request query, CancellationToken ct) => search.SearchAsync(query, ct);
    }
}
