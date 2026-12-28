using System.Security.Claims;
using DomusMind.Application.Abstractions.Security;

namespace DomusMind.Api.Auth;

public static class ExternalPrincipal
{
    public static ExternalIdentity? Read(ClaimsPrincipal? principal)
    {
        var issuer = principal?.FindFirstValue("iss");
        var subject = principal?.FindFirstValue("sub");
        return string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(subject) ? null :
            new ExternalIdentity(issuer, subject, principal?.FindFirstValue("email"),
                string.Equals(principal?.FindFirstValue("email_verified"), "true", StringComparison.OrdinalIgnoreCase));
    }

    public static ClaimsPrincipal Session(ExternalSession session) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString()),
         new Claim(ClaimTypes.Email, session.Email), new Claim("session_version", session.Version.ToString())],
        BffAuthenticationExtensions.CookieScheme));

    public static ClaimsPrincipal Pending(ExternalIdentity identity) => new(new ClaimsIdentity(
        [new Claim("iss", identity.Issuer), new Claim("sub", identity.Subject),
         new Claim("email", identity.Email ?? ""), new Claim("email_verified", identity.EmailVerified ? "true" : "false")],
        BffAuthenticationExtensions.PendingScheme));
}
