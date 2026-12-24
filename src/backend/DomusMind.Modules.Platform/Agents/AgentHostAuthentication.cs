using System.Security.Claims;
using System.Text.Encodings.Web;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>Scheme and policy names of the agent API. The scheme is never a default: web routes cannot be reached with it, and these routes cannot be reached with a web session.</summary>
internal static class AgentHostAuth
{
    public const string Scheme = "AgentHost";
    public const string ClaimPolicy = "AgentHostClaim";
    public const string WorkPolicy = AgentWorkAccess.Policy;

    public const string TypeClaim = "agent_token_type";
    public const string ItemClaim = AgentWorkAccess.ItemClaim;
    public const string GenerationClaim = AgentWorkAccess.GenerationClaim;

    public static void ConfigurePolicies(AuthorizationOptions options)
    {
        options.AddPolicy(ClaimPolicy, p => p.AddAuthenticationSchemes(Scheme).RequireAuthenticatedUser().RequireClaim(TypeClaim, AgentTokenTypes.Client));
        options.AddPolicy(WorkPolicy, p => p.AddAuthenticationSchemes(Scheme).RequireAuthenticatedUser().RequireClaim(TypeClaim, AgentTokenTypes.Work));
    }
}

/// <summary>The agent principal handlers work with: which client, and for a work token which item and generation.</summary>
internal sealed record AgentCaller(string ClientId, Guid? ItemId, int? Generation)
{
    public static AgentCaller From(ClaimsPrincipal user) => new(
        user.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
        Guid.TryParse(user.FindFirstValue(AgentHostAuth.ItemClaim), out var item) ? item : null,
        int.TryParse(user.FindFirstValue(AgentHostAuth.GenerationClaim), out var generation) ? generation : null);
}

/// <summary>Validates the bearer token of an agent call. A missing header is no result (401 through the policy); a bad token is a failure.</summary>
internal sealed class AgentHostAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AgentTokens tokens) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string Prefix = "Bearer ";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = tokens.Validate(header[Prefix.Length..].Trim());
        if (claims is null)
            return Task.FromResult(AuthenticateResult.Fail("The agent token is not valid."));

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, claims.ClientId),
                new Claim(AgentHostAuth.TypeClaim, claims.Type),
            ],
            Scheme.Name);
        if (claims.ItemId is { } item) identity.AddClaim(new Claim(AgentHostAuth.ItemClaim, item.Value.ToString("D")));
        if (claims.Generation is { } generation) identity.AddClaim(new Claim(AgentHostAuth.GenerationClaim, generation.ToString()));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
