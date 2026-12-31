using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[ValidateBffAntiForgeryToken]
[Route("api/families/{familyId:guid}/telegram/shared-agenda")]
public sealed class TelegramPublicationsController(ICurrentUser user, ICommandDispatcher commands, IQueryDispatcher queries) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<TelegramSharedAgendaSettings>(200)]
    public Task<IActionResult> SharedAgenda(Guid familyId, CancellationToken ct) => Respond(async () =>
        await queries.Dispatch(new GetTelegramSharedAgendaQuery(familyId, UserId()), ct));

    [HttpPut]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> SaveSharedAgenda(Guid familyId, SaveTelegramSharedAgendaRequest request,
        CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new SaveTelegramSharedAgendaCommand(familyId, UserId(), request), ct));

    private Guid UserId() => user.UserId ?? throw new UnauthorizedAccessException();
    private async Task<IActionResult> Respond(Func<Task<object>> action)
    {
        try { return Ok(await action()); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (TelegramOperationException error) { return Conflict(new { code = error.Code }); }
        catch (TelegramTransportUnavailableException) { return StatusCode(503, new { code = "telegram_unavailable" }); }
    }
}
