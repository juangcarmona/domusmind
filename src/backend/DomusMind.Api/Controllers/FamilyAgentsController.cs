using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/agents")]
public sealed class FamilyAgentsController(IQueryDispatcher queries) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<FamilyAgentModel>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var agents = await PlatformModule.GetFamilyAgentsAsync(queries, cancellationToken);
        return agents is null ? Forbid() : Ok(agents);
    }
}
