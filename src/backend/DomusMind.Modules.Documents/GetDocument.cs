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

internal static class GetDocument
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/documents/{documentId:guid}",
                async (Guid familyId, Guid documentId, HttpContext http, ICurrentUser user,
                    IQueryDispatcher queries, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try { return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value, documentId), ct)); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithName("GetDocument")
            .WithTags("Documents")
            .Produces<DocumentModel>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid UserId, Guid DocumentId) : IQuery<DocumentModel>;

    internal sealed class Handler(DocumentAccess access, IDomusMindDbContext? db = null)
        : IQueryHandler<Query, DocumentModel>
    {
        public async Task<DocumentModel> Handle(Query query, CancellationToken ct)
        {
            var member = await access.RequireMemberAsync(query.FamilyId, query.UserId, ct);
            var document = access.Readable(query.FamilyId, member).Where(x => x.Id == new DocumentId(query.DocumentId));
            var detail = await DocumentReadProjection.Project(document, member,
                await access.IsManagerAsync(query.FamilyId, member, ct)).SingleOrDefaultAsync(ct)
                ?? throw new DocumentException(404, "document_not_found");
            var readers = detail.CanManage
                ? await document.SelectMany(x => x.Grants).Select(x => x.MemberId).ToListAsync(ct)
                : [];
            return (await DocumentReadProjection.WithSynopses(db, query.FamilyId,
                [access.ApplyRecoveryPolicy(query.FamilyId, DocumentReadProjection.Map(detail,
                    readers.Select(x => x.Value).Order().ToList()))], ct))[0];
        }
    }
}
