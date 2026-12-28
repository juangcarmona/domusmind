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
[Route("api/families/{familyId:guid}/telegram")]
public sealed class TelegramIntegrationsController(ICurrentUser user, ICommandDispatcher commands,
    IQueryDispatcher queries) : ControllerBase
{
    [HttpGet("setup")]
    [ProducesResponseType<TelegramSetupInfo>(200)]
    public Task<IActionResult> Setup(Guid familyId, CancellationToken ct) => Respond(async () =>
        await queries.Dispatch(new GetTelegramSetupQuery(familyId, UserId()), ct));

    [HttpGet]
    [ProducesResponseType<TelegramIntegrationStatus>(200)]
    public Task<IActionResult> Status(Guid familyId, CancellationToken ct) => Respond(async () =>
        await queries.Dispatch(new GetTelegramIntegrationQuery(familyId, UserId()), ct));

    [HttpPost("pairing")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Pair(Guid familyId, PairTelegramGroupRequest request, CancellationToken ct)
        => Respond(async () => await commands.Dispatch(new PairTelegramGroupCommand(familyId,
            UserId(), request.ChatId), ct));

    [HttpDelete("pairing")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Disconnect(Guid familyId, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new DisconnectTelegramGroupCommand(familyId, UserId()), ct));

    [HttpPut("audience")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Attest(Guid familyId, AttestTelegramAudienceRequest request, CancellationToken ct)
        => Respond(async () => await commands.Dispatch(new AttestTelegramAudienceCommand(familyId,
            UserId(), request.BindingIds), ct));

    [HttpPost("identity/challenge")]
    [ProducesResponseType<TelegramChallengeIssued>(200)]
    public Task<IActionResult> Challenge(Guid familyId, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new BeginTelegramIdentityCommand(familyId, UserId()), ct));

    [HttpPost("identity/confirm")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Confirm(Guid familyId, ConfirmTelegramIdentityRequest request, CancellationToken ct)
        => Respond(async () => await commands.Dispatch(new ConfirmTelegramIdentityCommand(familyId,
            UserId(), request.ChallengeId), ct));

    [HttpDelete("identity")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Revoke(Guid familyId, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new RevokeTelegramIdentityCommand(familyId, UserId()), ct));

    [HttpPut("shopping-action")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> SetShoppingConsent(Guid familyId, TelegramShoppingConsentRequest request, CancellationToken ct)
        => Respond(async () => await commands.Dispatch(new SetTelegramShoppingConsentCommand(familyId, UserId(), request), ct));

    [HttpPut("document-answers")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> SetDocumentAnswerConsent(Guid familyId, TelegramDocumentAnswerConsentRequest request, CancellationToken ct)
        => Respond(async () => await commands.Dispatch(new SetTelegramDocumentAnswerConsentCommand(familyId, UserId(), request), ct));

    [HttpGet("read-grant")]
    [ProducesResponseType<TelegramReadSettings>(200)]
    public Task<IActionResult> ReadSettings(Guid familyId, CancellationToken ct) => Respond(async () =>
        await queries.Dispatch(new GetTelegramReadSettingsQuery(familyId, UserId()), ct));

    [HttpPost("read-grant")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> CreateReadGrant(Guid familyId, CreateTelegramReadGrantRequest request, CancellationToken ct)
        => Respond(async () => await commands.Dispatch(new CreateTelegramReadGrantCommand(familyId, UserId(), request), ct));

    [HttpDelete("read-grant")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> RevokeReadGrant(Guid familyId, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new RevokeTelegramReadGrantCommand(familyId, UserId()), ct));

    private Guid UserId() => user.UserId ?? throw new UnauthorizedAccessException();

    private async Task<IActionResult> Respond(Func<Task<object>> action)
    {
        try { return Ok(await action()); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (TelegramOperationException error)
        { return Conflict(new { code = error.Code }); }
        catch (TelegramTransportUnavailableException)
        { return StatusCode(503, new { code = "telegram_unavailable" }); }
    }
}
