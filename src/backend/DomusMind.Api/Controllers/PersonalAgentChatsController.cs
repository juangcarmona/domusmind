using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[ValidateBffAntiForgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[ProducesResponseType(StatusCodes.Status404NotFound)]
[ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
[Route("api/agents/personal/{id:guid}")]
public sealed class PersonalAgentChatsController(IQueryDispatcher queries, ICommandDispatcher commands) : ControllerBase
{
    [HttpGet("chat")]
    [ProducesResponseType<PersonalAgentChatView>(StatusCodes.Status200OK)]
    public Task<IResult> ReadAsync(Guid id, CancellationToken ct) => PlatformModule.ReadPersonalAgentChatAsync(queries, id, ct);

    [HttpPost("confirmation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IResult> ConfirmAsync(Guid id, ConfirmPersonalAgent body, CancellationToken ct) =>
        PlatformModule.ConfirmPersonalAgentAsync(commands, id, body, ct);

    [HttpPost("chat")]
    [ProducesResponseType<PersonalAgentMessageAccepted>(StatusCodes.Status202Accepted)]
    public Task<IResult> SendAsync(Guid id, NewPersonalAgentMessage body, CancellationToken ct) =>
        PlatformModule.SendPersonalAgentMessageAsync(commands, id, body, ct);

    [HttpPut("availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IResult> SetAvailabilityAsync(Guid id, PersonalAgentAvailability body, CancellationToken ct) =>
        PlatformModule.SetPersonalAgentAvailabilityAsync(commands, id, body, ct);
}
