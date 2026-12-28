using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[ValidateBffAntiForgeryToken]
[Tags("Documents")]
[Route("api/families/{familyId:guid}/documents/storage")]
public sealed class FamilyStorageController(ICurrentUser user, ICommandDispatcher commands) : ControllerBase
{
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetFolder(Guid familyId, SetFamilyFilesFolderRequest request, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        try
        {
            await DocumentsModule.ChangeFamilyFilesFolderAsync(commands, familyId, user.UserId!.Value, request, ct);
            return NoContent();
        }
        catch (DocumentException error)
        {
            return StatusCode(error.Status, new { code = error.Code });
        }
    }
}
