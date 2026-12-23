using DomusMind.Api.Auth;
using System.Text.Json.Serialization;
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
public sealed class DocumentsContentIndexController(ICurrentUser currentUser, ICommandDispatcher commands, IQueryDispatcher queries)
    : ControllerBase
{
    private Guid UserId => currentUser.UserId!.Value;

    [HttpGet("{documentId:guid}/index")]
    [ProducesResponseType<DocumentContentIndexModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> IndexStatus(Guid familyId, Guid documentId, CancellationToken ct) => Run(async () =>
        Ok(await queries.Dispatch(new GetDocumentContentIndexQuery(familyId, UserId, documentId), ct)));

    [HttpPost("{documentId:guid}/index")]
    [ProducesResponseType<DocumentContentIndexModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> SetIndex(Guid familyId, Guid documentId, SetDocumentIndexRequest request, CancellationToken ct) =>
        Run(async () => Ok(await commands.Dispatch(new SetDocumentContentIndexCommand(familyId, UserId,
            documentId, request.Enabled), ct)));

    [HttpPost("{documentId:guid}/index/refresh")]
    [ProducesResponseType<DocumentContentIndexModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> RefreshIndex(Guid familyId, Guid documentId, RefreshDocumentIndexRequest request,
        CancellationToken ct) => Run(async () => Ok(await commands.Dispatch(
            new RefreshDocumentContentIndexCommand(familyId, UserId, documentId, request.FileRevision), ct)));

    [HttpPost("search/content")]
    [ProducesResponseType<DocumentContentSearchModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Search(Guid familyId, SearchDocumentContentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await queries.Dispatch(new SearchDocumentContentQuery(familyId, UserId,
            request.Query, request.Mode), ct)));

    [HttpPost("questions")]
    [RequestSizeLimit(16 * 1024)]
    [ProducesResponseType<DocumentQuestionModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Ask(Guid familyId, DocumentQuestionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await queries.Dispatch(new AskDocumentQuestionQuery(familyId, UserId, request.Question,
            request.Locale, request.DocumentId, request.FileRevision), ct)));

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (DocumentException ex) { return StatusCode(ex.Status, new { code = ex.Code }); }
    }
}

public sealed record SetDocumentIndexRequest([property: JsonRequired] bool Enabled);
public sealed record SearchDocumentContentRequest(string Query, string Mode);

public sealed record RefreshDocumentIndexRequest(int FileRevision);
