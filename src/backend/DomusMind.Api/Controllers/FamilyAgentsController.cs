using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/agents")]
public sealed class FamilyAgentsController(IQueryDispatcher queries, ICommandDispatcher commands) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FamilyAgentModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var agents = await PlatformModule.GetFamilyAgentsAsync(queries, cancellationToken);
        return agents is null ? Forbid() : Ok(agents);
    }

    [HttpPut("{id}/name")]
    [ValidateBffAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IResult> Rename(string id, RenameFamilyAgent body, CancellationToken ct) =>
        PlatformModule.RenameFamilyAgentAsync(commands, id, body, ct);
}
