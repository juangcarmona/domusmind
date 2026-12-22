using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[ValidateBffAntiForgeryToken]
[Route("api/families/{familyId:guid}/documents")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DocumentsController(ICurrentUser currentUser, ICommandDispatcher commands, IQueryDispatcher queries)
    : ControllerBase
{
    private Guid UserId => currentUser.UserId!.Value;

    [HttpGet("status")]
    [ProducesResponseType<DocumentStatusModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Status(Guid familyId, CancellationToken ct) => Run(async () =>
        Ok(await queries.Dispatch(new GetDocumentsPilotStatusQuery(familyId, UserId), ct)));

    [HttpGet]
    [ProducesResponseType<DocumentListModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> List(Guid familyId, [FromQuery] string? title, [FromQuery] int offset,
        [FromQuery] Guid? assetId, CancellationToken ct) => Run(async () => Ok(await queries.Dispatch(
            new ListDocumentsQuery(familyId, UserId, title, offset, assetId), ct)));

    [HttpGet("{documentId:guid}")]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Detail(Guid familyId, Guid documentId, CancellationToken ct) => Run(async () =>
        Ok(await queries.Dispatch(new GetDocumentQuery(familyId, UserId, documentId), ct)));

    [HttpPost("pdf")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(DocumentPilotLimits.RequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentPilotLimits.RequestBytes, ValueCountLimit = 8)]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status201Created)]
    public Task<IActionResult> Upload(Guid familyId, [FromForm] UploadDocumentPdfForm form, CancellationToken ct) =>
        Run(async () =>
        {
            await using var content = form.Pdf.OpenReadStream();
            var response = await commands.Dispatch(new RegisterPdfCommand(familyId, UserId, form.RequestId,
                form.Title, form.Provenance, content, form.Pdf.Length, form.FamilyDocument), ct);
            if (form.AllowContentSearch && !form.FamilyDocument)
            {
                try
                {
                    var search = await commands.Dispatch(new SetDocumentContentIndexCommand(familyId, UserId, response.Id, true), ct);
                    response = response with { SearchState = search.State };
                }
                catch (DocumentException error)
                {
                    // The original was committed. A later retry is an indexing operation.
                    response = response with { SearchState = "failed", SearchError = error.Code };
                }
            }
            return CreatedAtAction(nameof(Detail), new { familyId, documentId = response.Id }, response);
        });

    [HttpPost("external")]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status201Created)]
    public Task<IActionResult> RegisterReference(Guid familyId, RegisterDocumentReferenceRequest request,
        CancellationToken ct) => Run(async () =>
        {
            var response = await commands.Dispatch(new RegisterDocumentReferenceCommand(familyId, UserId,
                request.RequestId, request.Title, request.Provenance, request.Url, request.FamilyDocument), ct);
            return CreatedAtAction(nameof(Detail), new { familyId, documentId = response.Id }, response);
        });

    [HttpPut("{documentId:guid}/pdf")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(DocumentPilotLimits.RequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = DocumentPilotLimits.RequestBytes, ValueCountLimit = 6)]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Replace(Guid familyId, Guid documentId, [FromForm] ReplaceDocumentPdfForm form,
        CancellationToken ct) => Run(async () =>
        {
            await using var content = form.Pdf.OpenReadStream();
            return Ok(await commands.Dispatch(new ReplaceDocumentPdfCommand(familyId, UserId, documentId,
                form.RequestId, form.ExpectedVersion, content, form.Pdf.Length), ct));
        });

    [HttpPut("{documentId:guid}/readers")]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> SetReaders(Guid familyId, Guid documentId, SetDocumentReadersRequest request,
        CancellationToken ct) => Run(async () => Ok(await commands.Dispatch(new SetDocumentReadersCommand(
            familyId, UserId, documentId, request.ExpectedVersion, request.MemberIds, request.ShareWithWholeFamily), ct)));

    [HttpPut("{documentId:guid}/asset")]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> SetAsset(Guid familyId, Guid documentId, SetDocumentAssetRequest request,
        CancellationToken ct) => Run(async () => Ok(await commands.Dispatch(new SetDocumentAssetCommand(
            familyId, UserId, documentId, request.ExpectedVersion, request.AssetId), ct)));

    [HttpDelete("{documentId:guid}/telegram-search")]
    [ProducesResponseType<DocumentModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> RevokeTelegramSearch(Guid familyId, Guid documentId, CancellationToken ct) => Run(async () =>
        Ok(await commands.Dispatch(new RevokeDocumentTelegramSearchCommand(familyId, UserId, documentId), ct)));

    [HttpDelete("{documentId:guid}")]
    public Task<IActionResult> Delete(Guid familyId, Guid documentId, [FromQuery] long expectedVersion, CancellationToken ct) =>
        Run(async () => Ok(await commands.Dispatch(new DeleteDocumentCommand(familyId, UserId, documentId, expectedVersion), ct)));

    [HttpGet("{documentId:guid}/pdf")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK, "application/pdf")]
    public Task<IActionResult> Download(Guid familyId, Guid documentId, [FromQuery] int? revision, CancellationToken ct) =>
        Run(async () =>
        {
            var pdf = await queries.Dispatch(new DownloadDocumentQuery(familyId, UserId, documentId, revision), ct);
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(pdf.Content, "application/pdf", pdf.Filename, enableRangeProcessing: false);
        });

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (DocumentException ex) { return StatusCode(ex.Status, new { code = ex.Code }); }
    }
}

public sealed record UploadDocumentPdfForm(Guid RequestId, string Title, string Provenance, IFormFile Pdf, bool AllowContentSearch = false, bool FamilyDocument = true);
public sealed record ReplaceDocumentPdfForm(Guid RequestId, long ExpectedVersion, IFormFile Pdf);
