using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal static class GetDocumentSynopsis
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents/{documentId:guid}/synopsis",
                async (Guid familyId, Guid documentId, HttpContext http, ICurrentUser user,
                    IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try { return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value, documentId), ct)); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("DocumentSynopsis")
            .Produces<DocumentSynopsisModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId, Guid DocumentId) : IQuery<DocumentSynopsisModel>;

    internal sealed class Handler(IDomusMindDbContext db, DocumentAccess access, IDocumentSynopsisGenerator? generator = null)
        : IQueryHandler<Query, DocumentSynopsisModel>
    {
        public async Task<DocumentSynopsisModel> Handle(Query query, CancellationToken ct)
        {
            var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
            var document = await access.Readable(query.FamilyId, member).Where(d => d.Id == new DocumentId(query.DocumentId))
                .Select(d => new { File = d.Revisions.OrderByDescending(r => r.Number).Select(r => new { r.Id, r.Number }).FirstOrDefault() })
                .SingleOrDefaultAsync(ct) ?? throw new DocumentException(404, "document_not_found");
            if (document.File is not { } file) throw new DocumentException(422, "document_index_pdf_required");
            var row = await db.Set<DocumentSynopsis>().AsNoTracking().SingleOrDefaultAsync(s => s.FileId == file.Id
                && s.DocumentId == new DocumentId(query.DocumentId) && s.FamilyId == query.FamilyId, ct);
            if (row is null) return new("unavailable", null, "automatic", file.Number, 0, null);
            var model = DocumentSynopsisMapping.Map(row);
            return generator is null && row.Source == "automatic" && row.State is "pending" or "processing" or "unavailable"
                ? model with { State = "unavailable" } : model;
        }
    }
}
