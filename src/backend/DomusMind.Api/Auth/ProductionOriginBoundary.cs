using System.Net;

namespace DomusMind.Api.Auth;

public sealed class ProductionOriginBoundary
{
    private static readonly HashSet<string> DelegatedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/oauth/authorize", "/oauth/login", "/oauth/token", "/oauth/revoke",
        "/oauth/herd-grant", "/oauth/authorizations", "/oauth/grants", "/oauth/revoke-consent",
        "/.well-known/oauth-authorization-server", "/.well-known/openid-configuration",
        "/.well-known/oauth-protected-resource/mcp",
        "/.well-known/jwks", "/mcp", "/signin-oidc",
    };

    private readonly RequestDelegate _next;
    private readonly Uri _origin;
    private readonly Uri? _privateIssuer;

    public ProductionOriginBoundary(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _origin = new Uri(configuration["Bff:Origin"]!);
        if (configuration.GetValue<bool>("Mcp:OAuth:Enabled") &&
            configuration.GetValue<bool>("Mcp:OAuth:HerdOnly") &&
            configuration.GetValue<bool>("Mcp:RequireOAuth") &&
            configuration.GetValue<bool>("Mcp:Capabilities:HouseholdReadOnly") &&
            !configuration.GetValue<bool>("Mcp:Capabilities:HouseholdWrites") &&
            Uri.TryCreate(configuration["Mcp:OAuth:Issuer"], UriKind.Absolute, out var issuer) &&
            issuer.Scheme == Uri.UriSchemeHttps && issuer.AbsolutePath == "/" &&
            issuer.UserInfo.Length == 0 && issuer.Query.Length == 0 && issuer.Fragment.Length == 0 &&
            IPAddress.TryParse(issuer.Host, out var address) && IsPrivate(address) &&
            string.Equals(configuration["Mcp:OAuth:Resource"], new Uri(issuer, "mcp").AbsoluteUri, StringComparison.Ordinal))
            _privateIssuer = issuer;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path == "/api/system/ping")
        {
            await _next(context);
            return;
        }

        var delegated = _privateIssuer is not null &&
            string.Equals(context.Request.Host.Value, _privateIssuer.Authority, StringComparison.OrdinalIgnoreCase) &&
            DelegatedPaths.Contains(context.Request.Path.Value?.TrimEnd('/') ?? "");
        if (!context.Request.IsHttps ||
            (!string.Equals(context.Request.Host.Value, _origin.Authority, StringComparison.OrdinalIgnoreCase) && !delegated))
        {
            context.Response.StatusCode = StatusCodes.Status421MisdirectedRequest;
            return;
        }
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Referrer-Policy"] = delegated ? "no-referrer" : "same-origin";
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
        await _next(context);
    }

    private static bool IsPrivate(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        return bytes.Length == 4 && (bytes[0] == 10 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31 ||
            bytes[0] == 192 && bytes[1] == 168);
    }
}
