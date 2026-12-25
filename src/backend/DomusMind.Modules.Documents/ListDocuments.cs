using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Documents;

internal static class ListDocuments
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents",
                async (Guid familyId, string? title, int? offset, Guid? assetId, HttpContext http,
                    ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value,
                            title, offset ?? 0, assetId), ct));
                    }
                    catch (DocumentException error)
                    {
                        return Results.Json(new { code = error.Code }, statusCode: error.Status);
                    }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentListModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId, string? Title, int Offset, Guid? AssetId = null)
        : IQuery<DocumentListModel>;

    internal sealed class Handler(DocumentAccess access, IDomusMindDbContext? db = null)
        : IQueryHandler<Query, DocumentListModel>
    {
        private const int PageSize = 50;

        public async Task<DocumentListModel> Handle(Query query, CancellationToken ct)
        {
            var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
            var documents = access.Readable(query.FamilyId, member);
            if (query.AssetId is { } asset)
                documents = documents.Where(document => document.AssetId == asset);
            var title = query.Title?.Trim();
            if (title?.Length > 160 || query.Offset < 0)
                throw new DocumentException(400, "invalid_document_search");
            if (!string.IsNullOrEmpty(title))
            {
                var escaped = title.ToLowerInvariant().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
                var pattern = "%" + escaped + "%";
                if (db is null) documents = documents.Where(x => EF.Functions.Like(x.Title.ToLower(), pattern, "\\"));
                else documents = documents.Where(x => EF.Functions.Like(x.Title.ToLower(), pattern, "\\") ||
                    db.Set<DocumentSynopsis>().Any(s => s.DocumentId == x.Id && s.FamilyId == query.FamilyId
                        && s.FileRevision == x.Revisions.Max(r => r.Number) && s.State == "ready" && s.Text != null
                        && EF.Functions.Like(s.Text.ToLower(), pattern, "\\")));
            }

            var result = await DocumentReadProjection.Project(documents.OrderByDescending(x => x.UpdatedAtUtc).ThenBy(x => x.Id)
                .Skip(query.Offset).Take(PageSize), member, await access.IsManagerAsync(query.FamilyId, member, ct)).ToListAsync(ct);
            return new DocumentListModel(await DocumentReadProjection.WithSynopses(db, query.FamilyId,
                result.Select(x => access.ApplyRecoveryPolicy(query.FamilyId, DocumentReadProjection.Map(x, []))).ToArray(), ct));
        }
    }
}
