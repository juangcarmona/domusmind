using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Calendar.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/google")]
public sealed class GoogleCalendarConnectionsController(IGoogleCalendarConnections connections, ICurrentUser user)
    : ControllerBase
{
    [HttpGet("auth-url")]
    [ProducesResponseType<GoogleCalendarAuthorizationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Start(Guid familyId, Guid memberId, string? redirectUri, CancellationToken ct)
    {
        try { return Ok(await connections.StartAsync(familyId, memberId, user.UserId!.Value, redirectUri ?? string.Empty, ct)); }
        catch (CalendarException ex) { return Error(ex); }
    }

    [HttpPost]
    [ProducesResponseType<ExternalCalendarConnectionDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Connect(Guid familyId, Guid memberId, ConnectGoogleCalendarRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await connections.ConnectAsync(familyId, memberId, user.UserId!.Value, request, ct);
            return Created($"/api/families/{familyId}/members/{memberId}/external-calendar-connections/{result.ConnectionId}", result);
        }
        catch (CalendarException ex) { return Error(ex); }
    }

    private IActionResult Error(CalendarException exception) => exception.Code switch
    {
        CalendarErrorCode.AccessDenied => Forbid(),
        CalendarErrorCode.ProviderNotConfigured => StatusCode(StatusCodes.Status503ServiceUnavailable),
        CalendarErrorCode.ConnectionAlreadyExists => Conflict(new { error = exception.Message }),
        _ => BadRequest(new { error = exception.Message }),
    };
}
