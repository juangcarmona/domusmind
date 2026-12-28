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
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Modules.Documents.DocumentWriteInputs;

namespace DomusMind.Modules.Documents;

internal static class RegisterDocumentReference
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/documents/external",
                async (Guid familyId, RegisterDocumentReferenceRequest request, HttpContext http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        var response = await commands.Dispatch(new Command(familyId, user.UserId!.Value, request.RequestId,
                            request.Title, request.Provenance, request.Url, request.FamilyDocument), ct);
                        return Results.CreatedAtRoute("GetDocument", new { familyId, documentId = response.Id }, response);
                    }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentModel>(StatusCodes.Status201Created);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid RequestId,
        string Title, string Provenance, string Url, bool FamilyDocument = false) : ICommand<DocumentModel>;

    internal sealed class Handler(DocumentsDbContext db, DocumentAccess access, IDocumentWriteLock writeLock, TimeProvider time, DocumentWrites writes) : ICommandHandler<Command, DocumentModel>
    {
        public async Task<DocumentModel> Handle(Command command, CancellationToken ct)
        {
            var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var title = RequireText(command.Title, 160);
            var provenance = RequireText(command.Provenance, 300);
            RequireRequestId(command.RequestId);
            var url = RequireText(command.Url, 2048);
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
                || uri.UserInfo.Length != 0 || uri.AbsoluteUri.Length > 2048)
                throw new DocumentException(400, "invalid_document_url");

            await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var existing = await writes.FindCreationAsync(command.FamilyId, owner, command.RequestId, ct);
            if (existing is not null)
            {
                RequireSameCreation(existing, title, provenance, uri.AbsoluteUri);
                return DocumentAccess.Map(existing, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
            }

            var document = new HouseholdDocument(new FamilyId(command.FamilyId), owner, command.RequestId,
                title, provenance, uri, time.GetUtcNow().UtcDateTime, command.FamilyDocument);
            db.Set<HouseholdDocument>().Add(document);
            return await writes.SaveAsync(document, owner, tx, ct);
        }
    }
}
