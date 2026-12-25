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

internal static class RegisterDocumentPdf
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/families/{familyId:guid}/documents/pdf",
                async (Guid familyId, HttpContext http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        var form = await DocumentForm.ReadAsync(http, 8, ct);
                        await using var content = form.Pdf.OpenReadStream();
                        var response = await commands.Dispatch(new Command(familyId, user.UserId!.Value, form.RequestId,
                            form.Title, form.Provenance, content, form.Pdf.Length, form.FamilyDocument), ct);
                        if (form.AllowContentSearch && !form.FamilyDocument)
                        {
                            try
                            {
                                var search = await commands.Dispatch(new SetDocumentContentIndex.Command(familyId,
                                    user.UserId!.Value, response.Id, true), ct);
                                response = response with { SearchState = search.State };
                            }
                            catch (DocumentException error)
                            {
                                // The original was committed. A later retry is an indexing operation.
                                response = response with { SearchState = "failed", SearchError = error.Code };
                            }
                        }
                        return Results.CreatedAtRoute("GetDocument", new { familyId, documentId = response.Id }, response);
                    }
                    catch (DocumentForm.Invalid) { return Results.Json(new { code = "invalid_document_request" }, statusCode: StatusCodes.Status400BadRequest); }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(DocumentPilotLimits.RequestBytes))
            .WithTags("Documents")
            .Accepts<DocumentForm.Upload>("multipart/form-data")
            .Produces<DocumentModel>(StatusCodes.Status201Created);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid RequestId,
        string Title, string Provenance, Stream Content, long Length, bool FamilyDocument = false) : ICommand<DocumentModel>;

    internal sealed class Handler(IngestDocumentPdf pdf) : ICommandHandler<Command, DocumentModel>
    {
        public Task<DocumentModel> Handle(Command command, CancellationToken ct) => pdf.RegisterAsync(command, ct);
    }
}
