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
[Route("api/families/{familyId:guid}/telegram/jobs")]
public sealed class TelegramPublicationsController(ICurrentUser user, ICommandDispatcher commands, IQueryDispatcher queries) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<TelegramPublicationsResponse>(200)]
    public Task<IActionResult> List(Guid familyId, CancellationToken ct) => Respond(async () =>
        await queries.Dispatch(new GetTelegramPublicationsQuery(familyId, UserId()), ct));
    [HttpPost]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Create(Guid familyId, TelegramPublicationRequest request, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new CreateTelegramPublicationCommand(familyId, UserId(), request), ct));
    [HttpPut("{jobId:guid}")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Update(Guid familyId, Guid jobId, TelegramPublicationRequest request, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new UpdateTelegramPublicationCommand(familyId, UserId(), jobId, request), ct));
    [HttpPost("{jobId:guid}/enable")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Enable(Guid familyId, Guid jobId, EnableTelegramPublicationRequest request, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new EnableTelegramPublicationCommand(familyId, UserId(), jobId, request), ct));
    [HttpPost("{jobId:guid}/pause")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Pause(Guid familyId, Guid jobId, TelegramPublicationRevisionRequest request, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new PauseTelegramPublicationCommand(familyId, UserId(), jobId, request.ExpectedRevision), ct));
    [HttpDelete("{jobId:guid}")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> Revoke(Guid familyId, Guid jobId, [FromQuery] long expectedRevision, CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new RevokeTelegramPublicationCommand(familyId, UserId(), jobId, expectedRevision), ct));
    [HttpGet("~/api/families/{familyId:guid}/telegram/shared-agenda")]
    [ProducesResponseType<TelegramSharedAgendaSettings>(200)]
    public Task<IActionResult> SharedAgenda(Guid familyId, [FromQuery] string? previewAtLocal, CancellationToken ct) => Respond(async () =>
        await queries.Dispatch(new GetTelegramSharedAgendaQuery(familyId, UserId(), previewAtLocal), ct));

    [HttpPut("~/api/families/{familyId:guid}/telegram/shared-agenda")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> SaveSharedAgenda(Guid familyId, SaveTelegramSharedAgendaRequest request,
        CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new SaveTelegramSharedAgendaCommand(familyId, UserId(), request), ct));

    [HttpPost("~/api/families/{familyId:guid}/telegram/shared-agenda/replace")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> ReplaceSharedAgenda(Guid familyId, ReplaceTelegramAgendaPublicationRequest request,
        CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new ReplaceTelegramAgendaPublicationCommand(familyId, UserId(), request), ct));

    [HttpPut("~/api/families/{familyId:guid}/telegram/shared-agenda/assistant")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> AllowAssistant(Guid familyId, AllowTelegramAssistantRequest request,
        CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new AllowTelegramAssistantCommand(familyId, UserId(), request), ct));

    [HttpPost("~/api/families/{familyId:guid}/telegram/shared-agenda/revoke")]
    [ProducesResponseType<TelegramMutationResult>(200)]
    public Task<IActionResult> RevokeSharedAgenda(Guid familyId, RevokeTelegramSharedAgendaRequest request,
        CancellationToken ct) => Respond(async () =>
        await commands.Dispatch(new RevokeTelegramSharedAgendaCommand(familyId, UserId(), request), ct));

    private Guid UserId() => user.UserId ?? throw new UnauthorizedAccessException();
    private async Task<IActionResult> Respond(Func<Task<object>> action)
    {
        try { return Ok(await action()); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (TelegramOperationException error) { return Conflict(new { code = error.Code }); }
        catch (TelegramTransportUnavailableException) { return StatusCode(503, new { code = "telegram_unavailable" }); }
    }
}
