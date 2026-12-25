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

internal static class UpdateDocumentSynopsis
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/families/{familyId:guid}/documents/{documentId:guid}/synopsis",
                async (Guid familyId, Guid documentId, UpdateDocumentSynopsisRequest request, HttpContext http,
                    ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try { return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value, documentId, request), ct)); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("DocumentSynopsis")
            .Produces<DocumentSynopsisModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId,
        UpdateDocumentSynopsisRequest Request) : ICommand<DocumentSynopsisModel>;

    internal sealed class Handler(IDomusMindDbContext db, DocumentAccess access, IDocumentWriteLock writeLock)
        : ICommandHandler<Command, DocumentSynopsisModel>
    {
        public async Task<DocumentSynopsisModel> Handle(Command command, CancellationToken ct)
        {
            var request = command.Request;
            var text = request.Text?.Trim();
            if (string.IsNullOrWhiteSpace(text) || text.Length > 240 || text.Any(char.IsControl))
                throw new DocumentException(400, "invalid_document_synopsis");
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            var member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var id = new DocumentId(command.DocumentId);
            var document = await access.Administrable(command.FamilyId, member).Include(d => d.Revisions)
                .SingleOrDefaultAsync(d => d.Id == id, ct) ?? throw new DocumentException(404, "document_not_found");
            var file = document.Revisions.MaxBy(r => r.Number);
            if (file is null) throw new DocumentException(422, "document_index_pdf_required");
            if (file.Number != request.FileRevision || document.Version != request.ExpectedDocumentVersion)
                throw new DocumentException(409, "document_changed");
            var row = await db.Set<DocumentSynopsis>().SingleOrDefaultAsync(s => s.FileId == file.Id, ct);
            if ((row?.Version ?? 0) != request.ExpectedSynopsisVersion)
                throw new DocumentException(409, "document_synopsis_changed");
            if (row is null)
            {
                row = new() { DocumentId = id, FamilyId = command.FamilyId, FileId = file.Id, FileRevision = file.Number };
                db.Set<DocumentSynopsis>().Add(row);
            }
            row.Text = text;
            row.Source = "manual";
            row.State = "ready";
            row.Version++;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return DocumentSynopsisMapping.Map(row);
        }
    }
}
