using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal static class DownloadDocument
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents/{documentId:guid}/pdf",
                async (Guid familyId, Guid documentId, int? revision, HttpContext http, ICurrentUser user,
                    IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        var pdf = await queries.Dispatch(new Query(familyId, user.UserId!.Value, documentId, revision), ct);
                        http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                        return Results.File(pdf.Content, "application/pdf", pdf.Filename, enableRangeProcessing: false);
                    }
                    catch (DocumentException error)
                    {
                        return Results.Json(new { code = error.Code }, statusCode: error.Status);
                    }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf");

    internal sealed record Query(Guid FamilyId, Guid UserId, Guid DocumentId, int? ExpectedRevision = null)
        : IQuery<Result>;

    internal sealed record Result(Stream Content, string Filename);

    internal sealed class Handler(DocumentAccess access, IDocumentStorage storage) : IQueryHandler<Query, Result>
    {
        public async Task<Result> Handle(Query query, CancellationToken ct)
        {
            var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
            var id = new DocumentId(query.DocumentId);
            var pdf = await access.Readable(query.FamilyId, member).Where(x => x.Id == id && x.ExternalUrl == null)
                .Select(x => new
                {
                    x.Title,
                    Revision = x.Revisions.OrderByDescending(r => r.Number)
                        .Select(r => new { r.Id, r.Number, r.Length }).FirstOrDefault(),
                }).SingleOrDefaultAsync(ct);
            if (pdf?.Revision is not { } revision) throw new DocumentException(404, "document_not_found");
            if (query.ExpectedRevision is { } expected && expected != revision.Number)
                throw new DocumentException(409, "document_changed");

            var filename = string.Concat(pdf.Title.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_')) + ".pdf";
            var original = storage.OpenPdf(query.FamilyId, revision.Id);
            try
            {
                if (original.Length == revision.Length) return new Result(original, filename);
            }
            catch (IOException)
            {
                // The mounted volume can disappear between opening the file and reading its length.
            }
            await original.DisposeAsync();
            throw new DocumentException(503, "document_storage_unavailable");
        }
    }
}
