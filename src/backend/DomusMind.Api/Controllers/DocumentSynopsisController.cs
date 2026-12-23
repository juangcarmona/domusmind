using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController, Authorize, ValidateBffAntiForgeryToken]
[Route("api/families/{familyId:guid}/documents/{documentId:guid}/synopsis")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DocumentSynopsisController(ICurrentUser user, ICommandDispatcher commands, IQueryDispatcher queries) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DocumentSynopsisModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Get(Guid familyId, Guid documentId, CancellationToken ct) => Run(async () =>
        Ok(await queries.Dispatch(new GetDocumentSynopsisQuery(familyId, user.UserId!.Value, documentId), ct)));

    [HttpPut]
    [ProducesResponseType<DocumentSynopsisModel>(StatusCodes.Status200OK)]
    public Task<IActionResult> Update(Guid familyId, Guid documentId, UpdateDocumentSynopsisRequest request, CancellationToken ct) => Run(async () =>
        Ok(await commands.Dispatch(new UpdateDocumentSynopsisCommand(familyId, user.UserId!.Value, documentId, request), ct)));

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (DocumentException ex) { return StatusCode(ex.Status, new { code = ex.Code }); }
    }
}
