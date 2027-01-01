using DomusMind.Api.Auth;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomusMind.Api.Controllers;

[ApiController]
public sealed class AccessController(IConfiguration configuration) : ControllerBase
{
    public sealed record InvitationRequest(string Email, bool Recovery = false);
    public sealed record InvitationResponse(string Email, DateTime ExpiresAtUtc, string Path);
    public sealed record AcceptRequest(string Token);

    [HttpGet("api/access/csrf")]
    [Authorize(AuthenticationSchemes = BffAuthenticationExtensions.PendingScheme)]
    public IActionResult PendingCsrf([FromServices] Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery)
    {
        if (configuration["Authentication:Mode"] != "oidc-bff") return NotFound();
        Response.Headers.CacheControl = "no-store";
        return Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    }

    [HttpPut("api/families/{familyId:guid}/members/{memberId:guid}/access-invitation")]
    [Authorize]
    public async Task<IActionResult> Invite(Guid familyId, Guid memberId, InvitationRequest request,
        [FromServices] ICurrentUser user, [FromServices] IMemberAccessInvitations invitations, CancellationToken cancellationToken)
    {
        if (configuration["Authentication:Mode"] != "oidc-bff") return NotFound();
        try
        {
            var invitation = request.Recovery
                ? await invitations.RecoverAsync(familyId, memberId, user.UserId!.Value, false, request.Email, cancellationToken)
                : await invitations.InviteAsync(familyId, memberId, user.UserId!.Value, request.Email, cancellationToken);
            Response.Headers.CacheControl = "no-store";
            return Ok(new InvitationResponse(invitation.Email, invitation.ExpiresAtUtc, "/access#" + invitation.Token));
        }
        catch (FamilyException e) { return StatusCode(e.Code == FamilyErrorCode.AccessDenied ? 403 : 400, new { error = e.Message }); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException e) { return Conflict(new { error = e.Message }); }
    }

    [HttpPut("api/platform/families/{familyId:guid}/members/{memberId:guid}/recovery")]
    [Authorize(Policy = "PlatformOperator")]
    [ProducesResponseType<InvitationResponse>(200)]
    public async Task<IActionResult> RecoverManager(Guid familyId, Guid memberId, InvitationRequest request,
        [FromServices] ICurrentUser user, [FromServices] IMemberAccessInvitations invitations, CancellationToken cancellationToken)
    {
        if (configuration["Authentication:Mode"] != "oidc-bff") return NotFound();
        try
        {
            var invitation = await invitations.RecoverAsync(familyId, memberId, user.UserId!.Value, true, request.Email, cancellationToken);
            Response.Headers.CacheControl = "no-store";
            return Ok(new InvitationResponse(invitation.Email, invitation.ExpiresAtUtc, "/access#" + invitation.Token));
        }
        catch (FamilyException) { return Forbid(); }
        catch (ArgumentException) { return BadRequest(); }
        catch (InvalidOperationException) { return Conflict(); }
    }

    [HttpGet("api/access/recovery-notices")]
    [ProducesResponseType<RecoveryMessage[]>(200)]
    [Authorize]
    public async Task<IActionResult> Notices([FromServices] ICurrentUser user, [FromServices] IExternalIdentityAccess access,
        CancellationToken cancellationToken)
    {
        if (configuration["Authentication:Mode"] != "oidc-bff") return NotFound();
        Response.Headers.CacheControl = "no-store";
        return Ok(await access.NoticesAsync(user.UserId!.Value, cancellationToken));
    }

    [HttpDelete("api/families/{familyId:guid}/members/{memberId:guid}/access-invitation")]
    [Authorize]
    public async Task<IActionResult> Revoke(Guid familyId, Guid memberId, [FromServices] ICurrentUser user,
        [FromServices] IMemberAccessInvitations invitations, CancellationToken cancellationToken)
    {
        if (configuration["Authentication:Mode"] != "oidc-bff") return NotFound();
        try
        {
            await invitations.RevokeAsync(familyId, memberId, user.UserId!.Value, cancellationToken);
            return NoContent();
        }
        catch (FamilyException) { return Forbid(); }
    }

    [HttpPost("api/access/accept")]
    [Authorize(AuthenticationSchemes = BffAuthenticationExtensions.PendingScheme)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(AcceptRequest request, [FromServices] IExternalIdentityAccess access, CancellationToken cancellationToken)
    {
        if (configuration["Authentication:Mode"] != "oidc-bff") return NotFound();
        var identity = ExternalPrincipal.Read(User);
        if (identity is null || identity.Issuer != configuration["Bff:Authority"]) return Forbid();
        var session = await access.AcceptAsync(identity, request.Token, cancellationToken);
        if (session is null) return BadRequest(new { error = "The invitation is invalid, expired or does not match your verified account." });
        await HttpContext.SignOutAsync(BffAuthenticationExtensions.PendingScheme);
        await HttpContext.SignInAsync(BffAuthenticationExtensions.CookieScheme, ExternalPrincipal.Session(session),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });
        return NoContent();
    }
}
