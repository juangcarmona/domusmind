using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Calendar.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections/{connectionId:guid}")]
public sealed class CalendarSharingController(ICalendarSharing sharing, ICurrentUser user) : ControllerBase
{
    [HttpGet("~/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-entries/{entryId:guid}/sharing")]
    [ProducesResponseType<CalendarEntrySharingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEntry(Guid familyId, Guid memberId, Guid entryId, CancellationToken cancellationToken)
    {
        try { return Ok(await sharing.GetEntryAsync(familyId, memberId, entryId, user.UserId!.Value, cancellationToken)); }
        catch (CalendarException ex) { return Error(ex); }
    }

    [HttpPut("feeds/{feedId:guid}/sharing")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetFeed(Guid familyId, Guid memberId, Guid connectionId, Guid feedId,
        CalendarSharingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await sharing.SetFeedAsync(familyId, memberId, connectionId, feedId, request, user.UserId!.Value, cancellationToken);
            return NoContent();
        }
        catch (CalendarException ex) { return Error(ex); }
    }

    [HttpPut("entries/{entryId:guid}/sharing")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetEntry(Guid familyId, Guid memberId, Guid connectionId, Guid entryId,
        CalendarSharingRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await sharing.SetEntryAsync(familyId, memberId, connectionId, entryId, request, user.UserId!.Value, cancellationToken);
            return NoContent();
        }
        catch (CalendarException ex) { return Error(ex); }
    }

    private IActionResult Error(CalendarException exception) => exception.Code switch
    {
        CalendarErrorCode.AccessDenied => Forbid(),
        CalendarErrorCode.ConnectionNotFound or CalendarErrorCode.EventNotFound => NotFound(),
        _ => BadRequest(new { error = exception.Message })
    };
}
