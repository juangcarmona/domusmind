using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[ValidateBffAntiForgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/families/{familyId:guid}/telegram/history")]
public sealed class TelegramMemberHistoryController(ICurrentUser user, TelegramMemberHistory history) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TelegramMemberHistory.View>> Read(Guid familyId, CancellationToken ct)
    {
        if (user.UserId is not { } actor) return Unauthorized();
        try
        {
            var view = await history.ReadAsync(familyId, actor, ct);
            if (view is null) return NotFound();
            return view;
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{pairingId:guid}/{generation:long}")]
    public async Task<IActionResult> Delete(Guid familyId, Guid pairingId, long generation, CancellationToken ct)
    {
        if (user.UserId is not { } actor) return Unauthorized();
        try
        {
            return await history.DeleteAsync(familyId, actor, pairingId, generation, ct) ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }
}
