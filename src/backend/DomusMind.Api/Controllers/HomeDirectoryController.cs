using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/families/{familyId:guid}/homes/directory")]
public sealed class HomeDirectoryController(ICurrentUser currentUser, IQueryDispatcher queries) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HomeDirectoryModel>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HomeDirectoryModel>> List(Guid familyId, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId) return Forbid();
        Response.Headers.CacheControl = "no-store";
        var directory = await OperationModule.ReadHomeDirectoryAsync(queries, familyId, userId, ct);
        if (directory is null) return Forbid();
        return Ok(directory);
    }
}
