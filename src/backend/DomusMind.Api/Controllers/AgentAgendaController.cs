using System.Globalization;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize(Policy = AgentWorkAccess.Policy)]
[Route("api/agent/agenda")]
public sealed class AgentAgendaController(IAgentAuthority authority, IWorkLeases leases, IQueryDispatcher queries) : ControllerBase
{
    [HttpGet("read")]
    [ProducesResponseType<AgendaReadToolResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Read([FromQuery] string day, CancellationToken ct, [FromQuery] bool mine = false)
    {
        var subject = AgentWorkAccess.SubjectOf(User);
        var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { } principal)
            return Refused(derived.Refusal);
        if (!principal.MayUse(ToolNames.ReadAgenda))
            return StatusCode(StatusCodes.Status403Forbidden);
        if (!await leases.IsCurrentAsync(principal.ItemId, principal.Generation, ct))
            return Conflict();

        if (Request.Query.Keys.Any(key => key is not ("day" or "mine")) || Request.Query["day"].Count != 1 ||
            Request.Query["mine"].Count > 1 ||
            (day is not ("today" or "tomorrow") &&
             !DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)))
            return BadRequest();

        var answer = await PlatformModule.ReadAgendaForAgentAsync(queries, principal, day, ct, mine);
        var current = await authority.DeriveAsync(subject, ct);
        if (current.Principal is not { } live)
            return Refused(current.Refusal);
        if (answer is null || !live.MayUse(ToolNames.ReadAgenda))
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
