using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize(Policy = AgentWorkAccess.Policy)]
[Route("api/agent/shopping")]
public sealed class AgentShoppingController(IAgentAuthority authority, IWorkLeases leases, IQueryDispatcher queries) : ControllerBase
{
    [HttpGet("read")]
    [ProducesResponseType<ShoppingReadToolResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Read(CancellationToken ct)
    {
        var subject = AgentWorkAccess.SubjectOf(User);
        var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { } principal)
            return Refused(derived.Refusal);
        if (!principal.MayUse(ToolNames.ReadShopping))
            return StatusCode(StatusCodes.Status403Forbidden);
        if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct))
            return Conflict();

        if (Request.Query.Count != 0)
            return BadRequest();

        var answer = await PlatformModule.ReadShoppingForAgentAsync(queries, principal, ct);
        var current = await authority.DeriveAsync(subject, ct);
        if (current.Principal is not { } live)
            return Refused(current.Refusal);
        if (answer is null || !live.MayUse(ToolNames.ReadShopping))
            return StatusCode(StatusCodes.Status403Forbidden);

        Response.Headers.CacheControl = "no-store";
        return Ok(answer);
    }

    private IActionResult Refused(AgentRefusal? refusal) => refusal switch
    {
        AgentRefusal.Forbidden => StatusCode(StatusCodes.Status403Forbidden),
        AgentRefusal.NotFound => NotFound(),
        AgentRefusal.Conflict => Conflict(),
        _ => Unauthorized(),
    };
}
