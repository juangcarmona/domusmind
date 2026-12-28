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
[ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
[Route("api/agents/personal-drafts")]
public sealed class PersonalAgentDraftsController(IQueryDispatcher queries, ICommandDispatcher commands) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PersonalAgentDraftList>(StatusCodes.Status200OK)]
    public Task<IResult> ListAsync(CancellationToken ct) => PlatformModule.ListPersonalAgentDraftsAsync(queries, ct);

    [HttpPost]
    [ProducesResponseType<PersonalAgentDraftView>(StatusCodes.Status201Created)]
    public Task<IResult> CreateAsync(SavePersonalAgentDraft body, CancellationToken ct) =>
        PlatformModule.CreatePersonalAgentDraftAsync(commands, body, ct);

    [HttpPut("{id:guid}")]
    [ProducesResponseType<PersonalAgentDraftView>(StatusCodes.Status200OK)]
    public Task<IResult> ChangeAsync(Guid id, SavePersonalAgentDraft body, CancellationToken ct) =>
        PlatformModule.ChangePersonalAgentDraftAsync(commands, id, body, ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IResult> RemoveAsync(Guid id, [FromQuery] Guid revision, CancellationToken ct) =>
        PlatformModule.RemovePersonalAgentDraftAsync(commands, id, revision, ct);
}
