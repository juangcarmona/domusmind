using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/families/{familyId:guid}/documents/telegram-imports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TelegramDocumentImportsController(ICurrentUser currentUser, IQueryDispatcher queries)
    : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<TelegramDocumentImportsModel>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(Guid familyId, CancellationToken ct)
    {
        try
        {
            return Ok(await queries.Dispatch(new GetTelegramDocumentImportsQuery(familyId, currentUser.UserId!.Value), ct));
        }
        catch (DocumentException ex) { return StatusCode(ex.Status, new { code = ex.Code }); }
    }
}
