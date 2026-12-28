using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.HouseholdAssets.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Modules.Documents.DocumentWriteInputs;

namespace DomusMind.Modules.Documents;

internal static class ReplaceDocumentPdf
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/families/{familyId:guid}/documents/{documentId:guid}/pdf",
                async (Guid familyId, Guid documentId, HttpContext http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        var form = await DocumentForm.ReadAsync(http, 6, ct, requireVersion: true);
                        await using var content = form.Pdf.OpenReadStream();
                        return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value, documentId,
                            form.RequestId, form.ExpectedVersion, content, form.Pdf.Length), ct));
                    }
                    catch (DocumentForm.Invalid) { return Results.Json(new { code = "invalid_document_request" }, statusCode: StatusCodes.Status400BadRequest); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(DocumentPilotLimits.RequestBytes))
            .WithTags("Documents")
            .Accepts<DocumentForm.Replace>("multipart/form-data")
            .Produces<DocumentModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId, Guid RequestId,
        long ExpectedVersion, Stream Content, long Length) : ICommand<DocumentModel>;

    internal sealed class Handler(DocumentsDbContext db, DocumentAccess access, IDocumentWriteLock writeLock, IDocumentStorage storage, TimeProvider time, DocumentWrites writes) : ICommandHandler<Command, DocumentModel>
    {
        public async Task<DocumentModel> Handle(Command command, CancellationToken ct)
        {
            var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            RequireRequestId(command.RequestId);
            await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var document = await writes.GetManagedAsync(command.FamilyId, owner, command.DocumentId, ct);
            if (document.ExternalUrl is not null) throw new DocumentException(409, "document_is_external");

            var existing = document.Revisions.SingleOrDefault(x => x.RequestId == command.RequestId);
            if (existing is null) DocumentWrites.RequireVersion(document, command.ExpectedVersion);
            await using var staged = await storage.StagePdfAsync(command.FamilyId, command.Content, command.Length, ct);
            if (existing is not null)
            {
                if (existing.Number == 1) throw new DocumentException(409, "document_request_conflict");
                RequireSamePdf(existing, staged);
                return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
            }

            var revisionId = Guid.NewGuid();
            document.AddPdf(revisionId, command.RequestId, staged.Length, staged.Digest, time.GetUtcNow().UtcDateTime);
            db.Set<DocumentSynopsis>().Add(new() { DocumentId = document.Id, FamilyId = command.FamilyId, FileId = revisionId, FileRevision = document.Revisions.Count });
            staged.Promote(revisionId);
            if (document.IsFamilyDocument) await writes.QueueIndexAsync(document, revisionId, ct);
            return (await writes.SaveAsync(document, owner, tx, ct)) with { SearchState = document.IsFamilyDocument ? "pending" : null };
        }
    }
}
