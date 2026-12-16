using DomusMind.Api.Auth;
using System.Security.Claims;
using System.Collections.Immutable;
using System.Text.Json;
using DomusMind.Contracts.Auth;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Features.Family.GetFamilyMembers;
using DomusMind.Contracts.Family;
using DomusMind.Application.Features.Family.GetFamily;
using DomusMind.Application.Features.Family.GetMyFamily;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;

namespace DomusMind.Api.Controllers;

[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class McpOAuthController : ControllerBase
{
    private readonly IAuthUserRepository _users;
    private readonly IQueryDispatcher _queryDispatcher;
    private readonly IPasswordHasher _passwords;
    private readonly IFamilyAuthorizationService _familyAuthorization;
    private readonly IOptions<McpOAuthOptions> _options;
    private readonly IConfiguration _configuration;
    private readonly IOpenIddictApplicationManager _applications;
    private readonly IOpenIddictAuthorizationManager _authorizations;
    private readonly IOpenIddictTokenManager _tokens;

    public McpOAuthController(
        IAuthUserRepository users,
        IQueryDispatcher queryDispatcher,
        IPasswordHasher passwords,
        IFamilyAuthorizationService familyAuthorization,
        IOptions<McpOAuthOptions> options,
        IConfiguration configuration,
        IOpenIddictApplicationManager applications,
        IOpenIddictAuthorizationManager authorizations,
        IOpenIddictTokenManager tokens)
    {
        _users = users;
        _queryDispatcher = queryDispatcher;
        _passwords = passwords;
        _familyAuthorization = familyAuthorization;
        _options = options;
        _configuration = configuration;
        _applications = applications;
        _authorizations = authorizations;
        _tokens = tokens;
    }

    [HttpGet("/.well-known/oauth-protected-resource/mcp")]
    [AllowAnonymous]
    public IActionResult ProtectedResourceMetadata()
    {
        if (!_options.Value.Enabled)
            return NotFound();

        return Ok(new
        {
            resource = _options.Value.Resource,
            authorization_servers = new[] { _options.Value.Issuer },
            scopes_supported = _options.Value.HerdOnly ? new[] { McpOAuthConstants.AgendaReadScope }
                : _configuration.GetValue<bool>("Mcp:Capabilities:HouseholdWrites")
                ? new[] { McpOAuthConstants.ReadScope, McpOAuthConstants.AgendaReadScope, McpOAuthConstants.WriteScope }
                : new[] { McpOAuthConstants.ReadScope, McpOAuthConstants.AgendaReadScope },
            bearer_methods_supported = new[] { "header" },
        });
    }

    [HttpGet("/oauth/authorize")]
    [HttpPost("/oauth/authorize")]
    [AllowAnonymous]
    public async Task<IActionResult> Authorize(CancellationToken cancellationToken)
    {
        if (!_options.Value.Enabled)
            return NotFound();

        if (HttpMethods.IsPost(Request.Method))
        {
            await HttpContext.RequestServices
                .GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
                .ValidateRequestAsync(HttpContext);
        }

        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenIddict request cannot be resolved.");
        if (_options.Value.HerdOnly && !string.Equals(request.ClientId, _options.Value.HerdClientId, StringComparison.Ordinal))
            return BadRequest(new { error = "client_unavailable_in_herd_pilot" });

        var principal = await AuthenticateAuthorizationUserAsync(cancellationToken);
        if (principal is null)
        {
            var returnUrl = Request.PathBase + Request.Path + Request.QueryString;
            return Challenge(
                new AuthenticationProperties { RedirectUri = returnUrl },
                McpOAuthConstants.CookieScheme);
        }

        if (!Guid.TryParse(
                principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue(OpenIddictConstants.Claims.Subject),
                out var userId))
        {
            return Unauthorized(new { error = "oauth_user_mapping_failed" });
        }

        Guid householdId;
        var householdParameter = request.GetParameter("household_id")?.ToString();
        if (string.IsNullOrEmpty(householdParameter) &&
            string.Equals(request.ClientId, _options.Value.HerdClientId, StringComparison.Ordinal))
        {
            // Resolve the authenticated adult's existing household inside DomusMind.
            // The connector does not discover or supply family identifiers before consent.
            var family = await _queryDispatcher.Dispatch(new GetMyFamilyQuery(userId), cancellationToken);
            householdId = family.FamilyId;
            request.SetParameter("household_id", householdId.ToString());
        }
        else if (!Guid.TryParse(householdParameter, out householdId) || householdId == Guid.Empty)
            return BadRequest(new { error = "household_selection_required" });

        var resourceValues = request.GetResources().ToArray();
        if (resourceValues.Length != 1 || !string.Equals(resourceValues[0], _options.Value.Resource, StringComparison.Ordinal))
            return BadRequest(new { error = "invalid_resource" });

        var requestedScopes = request.GetScopes().ToHashSet(StringComparer.Ordinal);
        var herdClient = string.Equals(request.ClientId, _options.Value.HerdClientId, StringComparison.Ordinal);
        if (herdClient && (!requestedScopes.Contains(McpOAuthConstants.AgendaReadScope) ||
                           requestedScopes.Contains(McpOAuthConstants.ReadScope) ||
                           requestedScopes.Contains(McpOAuthConstants.WriteScope)))
            return BadRequest(new { error = "herd_agenda_read_scope_required" });
        if (!herdClient && !requestedScopes.Contains(McpOAuthConstants.ReadScope))
            return BadRequest(new { error = "mcp_read_scope_required" });
        if (requestedScopes.Contains(McpOAuthConstants.WriteScope) &&
            !_configuration.GetValue<bool>("Mcp:Capabilities:HouseholdWrites"))
            return BadRequest(new { error = "mcp_write_scope_unavailable" });

        var user = await _users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.IsDisabled)
            return Unauthorized(new { error = "oauth_user_unavailable" });

        if (!await _familyAuthorization.CanAccessFamilyAsync(userId, householdId, cancellationToken))
            return Forbid();

        var selectedChildren = herdClient
            ? await GetAuthorizedChildrenAsync(userId, householdId, cancellationToken)
            : [];
        if (herdClient && selectedChildren.Length == 0)
            return Forbid();

        if (!HttpMethods.IsPost(Request.Method))
            return ConsentPage(
                request.ClientId ?? "unknown-client",
                householdId,
                requestedScopes.Contains(McpOAuthConstants.WriteScope),
                herdClient,
                selectedChildren,
                _options.Value.RefreshTokenLifetimeDays);

        if (!string.Equals(Request.Form["consent"], "allow", StringComparison.Ordinal))
            return BadRequest(new { error = "consent_required" });

        var integrationName = string.Empty;
        DateTimeOffset? grantExpiresAtUtc = null;
        Guid[] selectedMemberIds = [];
        if (herdClient)
        {
            integrationName = Request.Form["integration_name"].ToString().Trim();
            if (integrationName.Length is < 1 or > 80 || integrationName.Any(char.IsControl))
                return BadRequest(new { error = "integration_name_required" });

            var selected = new HashSet<Guid>();
            foreach (var value in Request.Form["member_ids"])
            {
                if (!Guid.TryParse(value, out var memberId) || !selected.Add(memberId))
                    return BadRequest(new { error = "invalid_member_selection" });
            }
            if (selected.Count == 0 || selected.Except(selectedChildren.Select(member => member.MemberId)).Any())
                return BadRequest(new { error = "invalid_member_selection" });
            selectedMemberIds = selected.Order().ToArray();
            grantExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(_options.Value.RefreshTokenLifetimeDays);
        }

        var identity = new ClaimsIdentity(
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            OpenIddictConstants.Claims.Name,
            OpenIddictConstants.Claims.Role);
        identity.SetClaim(OpenIddictConstants.Claims.Subject, user.UserId.ToString());
        identity.SetClaim(OpenIddictConstants.Claims.Email, user.Email);
        identity.SetClaim(OpenIddictConstants.Claims.Name, user.DisplayName ?? user.Email);
        identity.SetClaim(McpOAuthConstants.HouseholdClaim, householdId.ToString());
        if (herdClient)
        {
            identity.SetClaim(McpOAuthConstants.IntegrationNameClaim, integrationName);
            identity.SetClaim(McpAuthorizationClaims.GrantExpiresAtUtc, grantExpiresAtUtc!.Value.ToString("O"));
            foreach (var memberId in selectedMemberIds)
                identity.AddClaim(new Claim(McpOAuthConstants.MemberClaim, memberId.ToString()));
        }

        var tokenPrincipal = new ClaimsPrincipal(identity);
        tokenPrincipal.SetScopes(requestedScopes);
        tokenPrincipal.SetResources(_options.Value.Resource);
        tokenPrincipal.SetDestinations(static claim => claim.Type switch
        {
            OpenIddictConstants.Claims.Email or OpenIddictConstants.Claims.Name =>
                [OpenIddictConstants.Destinations.AccessToken, OpenIddictConstants.Destinations.IdentityToken],
            McpOAuthConstants.HouseholdClaim => [OpenIddictConstants.Destinations.AccessToken],
            McpOAuthConstants.MemberClaim or McpOAuthConstants.IntegrationNameClaim =>
                [OpenIddictConstants.Destinations.AccessToken],
            McpAuthorizationClaims.GrantExpiresAtUtc => [OpenIddictConstants.Destinations.AccessToken],
            _ => [OpenIddictConstants.Destinations.AccessToken],
        });

        if (herdClient)
        {
            var application = await _applications.FindByClientIdAsync(_options.Value.HerdClientId, cancellationToken);
            if (application is null)
                return BadRequest(new { error = "herd_client_unavailable" });

            var descriptor = new OpenIddictAuthorizationDescriptor
            {
                ApplicationId = await _applications.GetIdAsync(application, cancellationToken),
                CreationDate = DateTimeOffset.UtcNow,
                Principal = tokenPrincipal,
                Status = OpenIddictConstants.Statuses.Valid,
                Subject = user.UserId.ToString(),
                Type = OpenIddictConstants.AuthorizationTypes.AdHoc,
            };
            descriptor.Properties.Add("integration_name", JsonSerializer.SerializeToElement(integrationName));
            descriptor.Properties.Add("household_id", JsonSerializer.SerializeToElement(householdId));
            descriptor.Properties.Add("member_ids", JsonSerializer.SerializeToElement(selectedMemberIds));
            descriptor.Properties.Add("expires_at_utc", JsonSerializer.SerializeToElement(grantExpiresAtUtc!.Value));
            descriptor.Scopes.UnionWith(requestedScopes);
            var authorization = await _authorizations.CreateAsync(descriptor, cancellationToken);
            identity.SetAuthorizationId(await _authorizations.GetIdAsync(authorization, cancellationToken));
        }

        return SignIn(tokenPrincipal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpGet("/oauth/herd-grant")]
    [AllowAnonymous]
    public async Task<IActionResult> CurrentHerdGrant(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        if (!_options.Value.Enabled) return NotFound();
        var result = await HttpContext.AuthenticateAsync("OpenIddict.Validation.AspNetCore");
        var principal = result.Principal;
        if (!result.Succeeded || principal is null) return Unauthorized();
        if (!principal.HasScope(McpOAuthConstants.AgendaReadScope) ||
            principal.HasScope(McpOAuthConstants.ReadScope) || principal.HasScope(McpOAuthConstants.WriteScope) ||
            !principal.GetAudiences().Contains(_options.Value.Resource) ||
            !Guid.TryParse(principal.GetClaim(OpenIddictConstants.Claims.Subject), out var userId) ||
            !Guid.TryParse(principal.GetClaim(McpOAuthConstants.HouseholdClaim), out var householdId))
            return StatusCode(StatusCodes.Status403Forbidden);
        var authorizationId = principal.GetAuthorizationId();
        var authorization = string.IsNullOrEmpty(authorizationId) ? null :
            await _authorizations.FindByIdAsync(authorizationId, cancellationToken);
        var application = await _applications.FindByClientIdAsync(_options.Value.HerdClientId, cancellationToken);
        var user = await _users.FindByIdAsync(userId, cancellationToken);
        if (authorization is null || application is null || user is null || user.IsDisabled ||
            !string.Equals(await _authorizations.GetStatusAsync(authorization, cancellationToken), OpenIddictConstants.Statuses.Valid, StringComparison.Ordinal) ||
            !string.Equals(await _authorizations.GetSubjectAsync(authorization, cancellationToken), userId.ToString(), StringComparison.Ordinal) ||
            !string.Equals(await _authorizations.GetApplicationIdAsync(authorization, cancellationToken), await _applications.GetIdAsync(application, cancellationToken), StringComparison.Ordinal) ||
            !await _familyAuthorization.CanAccessFamilyAsync(userId, householdId, cancellationToken) ||
            !await HerdGrantIsCurrentAsync(principal, userId, householdId, cancellationToken))
            return StatusCode(StatusCodes.Status403Forbidden);
        var family = await _queryDispatcher.Dispatch(new GetFamilyQuery(householdId, userId), cancellationToken);
        return Ok(new
        {
            authorizationId,
            integrationName = principal.GetClaim(McpOAuthConstants.IntegrationNameClaim),
            householdId,
            memberIds = principal.FindAll(McpOAuthConstants.MemberClaim).Select(claim => Guid.Parse(claim.Value)).Order().ToArray(),
            scopes = new[] { McpOAuthConstants.AgendaReadScope },
            expiresAtUtc = principal.GetClaim(McpAuthorizationClaims.GrantExpiresAtUtc),
            householdTimeZone = family.TimeZoneId,
            timeZoneAuthority = "domusmind:household-settings",
        });
    }

    [HttpGet("/oauth/authorizations")]
    [AllowAnonymous]
    public async Task<IActionResult> ListHerdAuthorizations(CancellationToken cancellationToken)
    {
        var principal = await AuthenticateAuthorizationUserAsync(cancellationToken);
        if (principal is null ||
            !Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        if (!_options.Value.Enabled)
            return NotFound();

        Response.Headers.CacheControl = "no-store";
        return Ok(await GetHerdAuthorizationsAsync(userId, cancellationToken));
    }

    [HttpGet("/oauth/grants")]
    [AllowAnonymous]
    public async Task<IActionResult> GrantManagement(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!_options.Value.Enabled) return NotFound();
        var cookie = await HttpContext.AuthenticateAsync(McpOAuthConstants.CookieScheme);
        if (!cookie.Succeeded || cookie.Principal is null ||
            !Guid.TryParse(cookie.Principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Challenge(new AuthenticationProperties { RedirectUri = "/oauth/grants" }, McpOAuthConstants.CookieScheme);
        var grants = await GetHerdAuthorizationsAsync(userId, cancellationToken);
        var token = HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
            .GetAndStoreTokens(HttpContext).RequestToken;
        var rows = grants.Select(grant =>
        {
            var value = JsonSerializer.SerializeToElement(grant);
            return $"<li><strong>{System.Net.WebUtility.HtmlEncode(value.GetProperty("integrationName").GetString())}</strong> — selected-child agenda, read only. " +
                $"<p>Selected children: {value.GetProperty("memberIds").GetArrayLength()}. Granted: {System.Net.WebUtility.HtmlEncode(value.GetProperty("grantedAtUtc").ToString())}. Expires: {System.Net.WebUtility.HtmlEncode(value.GetProperty("expiresAtUtc").ToString())}.</p>" +
                $"<form method=\"post\" action=\"/oauth/revoke-consent\"><input type=\"hidden\" name=\"authorizationId\" value=\"{System.Net.WebUtility.HtmlEncode(value.GetProperty("authorizationId").GetString())}\">" +
                $"<input type=\"hidden\" name=\"__RequestVerificationToken\" value=\"{System.Net.WebUtility.HtmlEncode(token)}\"><button type=\"submit\">Revoke this grant</button></form></li>";
        });
        return Content("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Shepherd grants</title></head><body><main><h1>Shepherd access</h1>" +
            (grants.Count == 0 ? "<p>No active Shepherd grants.</p>" : "<p>Revoking a grant stops its next read and token renewal.</p><ul>"+string.Join("", rows)+"</ul>")+
            "</main></body></html>", "text/html");
    }

    private async Task<List<object>> GetHerdAuthorizationsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var application = await _applications.FindByClientIdAsync(_options.Value.HerdClientId, cancellationToken);
        if (application is null)
            return [];
        var applicationId = await _applications.GetIdAsync(application, cancellationToken);
        var grants = new List<object>();
        await foreach (var authorization in _authorizations.FindBySubjectAsync(userId.ToString(), cancellationToken))
        {
            if (!string.Equals(await _authorizations.GetStatusAsync(authorization, cancellationToken), OpenIddictConstants.Statuses.Valid, StringComparison.Ordinal) ||
                !string.Equals(await _authorizations.GetApplicationIdAsync(authorization, cancellationToken), applicationId, StringComparison.Ordinal) ||
                !await _authorizations.HasScopesAsync(authorization, [McpOAuthConstants.AgendaReadScope], cancellationToken))
                continue;

            var properties = await _authorizations.GetPropertiesAsync(authorization, cancellationToken);
            if (!properties.TryGetValue("integration_name", out var nameValue) || nameValue.ValueKind != JsonValueKind.String ||
                !properties.TryGetValue("household_id", out var householdValue) || !householdValue.TryGetGuid(out var householdId) ||
                !properties.TryGetValue("member_ids", out var membersValue) || membersValue.ValueKind != JsonValueKind.Array)
                continue;

            grants.Add(new
            {
                authorizationId = await _authorizations.GetIdAsync(authorization, cancellationToken),
                integrationName = nameValue.GetString(),
                householdId,
                memberIds = membersValue.EnumerateArray().Where(value => value.TryGetGuid(out _)).Select(value => value.GetGuid()).ToArray(),
                scopes = new[] { McpOAuthConstants.AgendaReadScope },
                grantedAtUtc = await _authorizations.GetCreationDateAsync(authorization, cancellationToken),
                expiresAtUtc = properties.TryGetValue("expires_at_utc", out var expiresValue) && expiresValue.TryGetDateTimeOffset(out var expiresAt)
                    ? expiresAt
                    : (DateTimeOffset?)null,
                revokeUrl = "/oauth/revoke-consent",
            });
        }

        return grants;
    }

    [HttpPost("/oauth/token")]
    [AllowAnonymous]
    public async Task<IActionResult> Token(CancellationToken cancellationToken)
    {
        if (!_options.Value.Enabled)
            return NotFound();

        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenIddict request cannot be resolved.");
        if (_options.Value.HerdOnly && !string.Equals(request.ClientId, _options.Value.HerdClientId, StringComparison.Ordinal))
            return BadRequest(new { error = "client_unavailable_in_herd_pilot" });

        if (!HasExactResource(request))
            return BadRequest(new { error = "invalid_resource" });

        if (!request.IsAuthorizationCodeGrantType() && !request.IsRefreshTokenGrantType())
            return BadRequest(new { error = "unsupported_grant_type" });

        var result = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded || result.Principal is null)
            return Forbid();

        var subject = result.Principal.FindFirstValue(OpenIddictConstants.Claims.Subject);
        var household = result.Principal.FindFirstValue(McpOAuthConstants.HouseholdClaim);
        if (!Guid.TryParse(subject, out var userId) || !Guid.TryParse(household, out var householdId))
            return Forbid();

        var user = await _users.FindByIdAsync(userId, cancellationToken);
        if (user is null || user.IsDisabled ||
            !await _familyAuthorization.CanAccessFamilyAsync(userId, householdId, cancellationToken))
        {
            return Forbid();
        }

        if (string.Equals(request.ClientId, _options.Value.HerdClientId, StringComparison.Ordinal) &&
            !await HerdGrantIsCurrentAsync(result.Principal, userId, householdId, cancellationToken))
            return Forbid();

        result.Principal.SetResources(_options.Value.Resource);
        return SignIn(result.Principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpPost("/oauth/revoke-consent")]
    [AllowAnonymous]
    public async Task<IActionResult> RevokeConsent(
        [FromForm] string authorizationId,
        CancellationToken cancellationToken)
    {
        await HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
            .ValidateRequestAsync(HttpContext);

        var principal = await AuthenticateAuthorizationUserAsync(cancellationToken);
        if (principal is null ||
            !Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        if (!_options.Value.Enabled || string.IsNullOrWhiteSpace(authorizationId))
            return BadRequest(new { error = "authorization_required" });

        var authorization = await _authorizations.FindByIdAsync(authorizationId.Trim(), cancellationToken);
        var applicationId = authorization is null
            ? null
            : await _authorizations.GetApplicationIdAsync(authorization, cancellationToken);
        var genericApplication = await _applications.FindByClientIdAsync(_options.Value.ClientId, cancellationToken);
        var herdApplication = await _applications.FindByClientIdAsync(_options.Value.HerdClientId, cancellationToken);
        var isKnownApplication = applicationId is not null &&
            (genericApplication is not null && string.Equals(applicationId, await _applications.GetIdAsync(genericApplication, cancellationToken), StringComparison.Ordinal) ||
             herdApplication is not null && string.Equals(applicationId, await _applications.GetIdAsync(herdApplication, cancellationToken), StringComparison.Ordinal));
        if (authorization is null || !isKnownApplication ||
            !string.Equals(
                await _authorizations.GetSubjectAsync(authorization, cancellationToken),
                userId.ToString(),
                StringComparison.Ordinal) ||
            !string.Equals(
                await _authorizations.GetStatusAsync(authorization, cancellationToken),
                OpenIddictConstants.Statuses.Valid,
                StringComparison.Ordinal) ||
            !string.Equals(
                await _authorizations.GetTypeAsync(authorization, cancellationToken),
                OpenIddictConstants.AuthorizationTypes.AdHoc,
                StringComparison.Ordinal) ||
            (!await _authorizations.HasScopesAsync(authorization, [McpOAuthConstants.ReadScope], cancellationToken) &&
             !await _authorizations.HasScopesAsync(authorization, [McpOAuthConstants.AgendaReadScope], cancellationToken)))
        {
            return NotFound();
        }

        await foreach (var token in _tokens.FindByAuthorizationIdAsync(authorizationId.Trim(), cancellationToken))
        {
            if (await _tokens.HasStatusAsync(token, OpenIddictConstants.Statuses.Valid, cancellationToken))
                await _tokens.TryRevokeAsync(token, cancellationToken);
        }
        await _authorizations.TryRevokeAsync(authorization, cancellationToken);

        if (Request.GetTypedHeaders().Accept?.Any(value => value.MediaType.Value == "text/html") == true)
            return Content("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Access revoked</title><main><h1>Access revoked</h1><p>This grant can no longer read agendas or renew its tokens.</p><a href=\"/oauth/grants\">Review remaining grants</a></main></html>", "text/html");
        return NoContent();
    }

    [HttpGet("/oauth/login")]
    [AllowAnonymous]
    public IActionResult LoginPage([FromQuery] string? returnUrl)
    {
        if (!Url.IsLocalUrl(returnUrl))
            return BadRequest(new { error = "invalid_return_url" });

        if (_configuration["Authentication:Mode"] == "oidc-bff")
            return Challenge(new AuthenticationProperties { RedirectUri = returnUrl }, BffAuthenticationExtensions.OidcScheme);

        var token = HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
            .GetAndStoreTokens(HttpContext)
            .RequestToken;
        var encodedReturnUrl = System.Net.WebUtility.HtmlEncode(returnUrl);
        var encodedToken = System.Net.WebUtility.HtmlEncode(token);

        return Content($"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>DomusMind authorization</title></head>
            <body>
              <main>
                <h1>Sign in to DomusMind</h1>
                <form method="post" action="/oauth/login">
                  <input type="hidden" name="returnUrl" value="{encodedReturnUrl}">
                  <input type="hidden" name="__RequestVerificationToken" value="{encodedToken}">
                  <label>Email <input name="email" type="email" autocomplete="username" required></label>
                  <label>Password <input name="password" type="password" autocomplete="current-password" required></label>
                  <button type="submit">Continue</button>
                </form>
              </main>
            </body>
            </html>
            """, "text/html");
    }

    [HttpPost("/oauth/login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromForm] string email,
        [FromForm] string password,
        [FromForm] string returnUrl,
        CancellationToken cancellationToken)
    {
        if (_configuration["Authentication:Mode"] == "oidc-bff") return NotFound();
        await HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
            .ValidateRequestAsync(HttpContext);

        if (!Url.IsLocalUrl(returnUrl))
            return BadRequest(new { error = "invalid_return_url" });

        var user = await _users.FindByEmailAsync(email.Trim(), cancellationToken);
        if (user is null || user.IsDisabled || !_passwords.Verify(password, user.PasswordHash))
            return Unauthorized(new { error = "invalid_credentials" });

        var identity = new ClaimsIdentity(McpOAuthConstants.CookieScheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Email, user.Email));
        identity.AddClaim(new Claim(ClaimTypes.Name, user.DisplayName ?? user.Email));
        await HttpContext.SignInAsync(
            McpOAuthConstants.CookieScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });

        return LocalRedirect(returnUrl);
    }

    private async Task<ClaimsPrincipal?> AuthenticateAuthorizationUserAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return User;

        if (_configuration["Authentication:Mode"] == "oidc-bff") return null;
        var cookie = await HttpContext.AuthenticateAsync(McpOAuthConstants.CookieScheme);
        return cookie.Succeeded ? cookie.Principal : null;
    }

    private IActionResult ConsentPage(
        string clientId,
        Guid householdId,
        bool writeRequested,
        bool herdClient,
        IReadOnlyCollection<MemberDirectoryItemResponse> selectedChildren,
        int grantLifetimeDays)
    {
        var encodedClientId = System.Net.WebUtility.HtmlEncode(clientId);
        var encodedHouseholdId = System.Net.WebUtility.HtmlEncode(householdId.ToString());
        var token = HttpContext.RequestServices
            .GetRequiredService<Microsoft.AspNetCore.Antiforgery.IAntiforgery>()
            .GetAndStoreTokens(HttpContext)
            .RequestToken;
        var encodedToken = System.Net.WebUtility.HtmlEncode(token);
        var action = System.Net.WebUtility.HtmlEncode(Request.PathBase + Request.Path + Request.QueryString);
        var request = HttpContext.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("The OpenIddict request cannot be resolved.");
        var hiddenFields = string.Join("\n                  ", new[]
        {
            HiddenInput("client_id", request.GetParameter("client_id")),
            HiddenInput("response_type", request.GetParameter("response_type")),
            HiddenInput("redirect_uri", request.GetParameter("redirect_uri")),
            HiddenInput("scope", request.GetParameter("scope")),
            HiddenInput("resource", request.GetParameter("resource")),
            HiddenInput("code_challenge", request.GetParameter("code_challenge")),
            HiddenInput("code_challenge_method", request.GetParameter("code_challenge_method")),
            HiddenInput("nonce", request.GetParameter("nonce")),
            HiddenInput("state", request.GetParameter("state")),
            HiddenInput("household_id", request.GetParameter("household_id")),
        }.Where(value => value is not null)!);
        var herdFields = herdClient
            ? $"""
              <p>Give this named Herd agent access only to the selected children's agendas for {grantLifetimeDays} days. You can revoke this grant earlier.</p>
              <label>Agent name <input name="integration_name" maxlength="80" value="shepherd" readonly required></label>
              <fieldset><legend>Children whose agendas this agent may read</legend>
                {string.Join("\n                ", selectedChildren.Select(member => $"<label><input type=\"checkbox\" name=\"member_ids\" value=\"{System.Net.WebUtility.HtmlEncode(member.MemberId.ToString())}\">{System.Net.WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(member.PreferredName) ? member.Name : member.PreferredName)}</label>"))}
              </fieldset>
              """
            : string.Empty;
        var accessDescription = herdClient
            ? "read-only access to the selected members' agendas"
            : writeRequested ? "read and confirmed-write" : "read-only";

        return Content($"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>DomusMind authorization</title></head>
            <body>
              <main>
                <h1>Allow MCP access to DomusMind?</h1>
                <p>Client <strong>{encodedClientId}</strong> requests {accessDescription} for household <strong>{encodedHouseholdId}</strong>.</p>
                <form method="post" action="{action}">
                  <input type="hidden" name="__RequestVerificationToken" value="{encodedToken}">
                  {hiddenFields}
                  {herdFields}
                  <button type="submit" name="consent" value="allow">Allow</button>
                  <button type="submit" name="consent" value="deny">Deny</button>
                </form>
              </main>
            </body>
            </html>
            """, "text/html");
    }

    private async Task<MemberDirectoryItemResponse[]> GetAuthorizedChildrenAsync(
        Guid userId,
        Guid householdId,
        CancellationToken cancellationToken)
    {
        var members = await _queryDispatcher.Dispatch(
            new GetFamilyMembersQuery(householdId, userId), cancellationToken);
        var authorizer = members.FirstOrDefault(member => member.IsCurrentUser);
        if (authorizer is null || !string.Equals(authorizer.Role, "Adult", StringComparison.OrdinalIgnoreCase))
            return [];

        return members
            .Where(member => string.Equals(member.Role, "Child", StringComparison.OrdinalIgnoreCase))
            .OrderBy(member => member.PreferredName ?? member.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private async Task<bool> HerdGrantIsCurrentAsync(
        ClaimsPrincipal principal,
        Guid userId,
        Guid householdId,
        CancellationToken cancellationToken)
    {
        var integrationName = principal.FindFirstValue(McpOAuthConstants.IntegrationNameClaim);
        var expiresAt = principal.FindFirstValue(McpAuthorizationClaims.GrantExpiresAtUtc);
        var memberIds = principal.FindAll(McpOAuthConstants.MemberClaim)
            .Select(claim => Guid.TryParse(claim.Value, out var memberId) ? memberId : Guid.Empty)
            .Where(memberId => memberId != Guid.Empty)
            .ToHashSet();
        if (string.IsNullOrWhiteSpace(integrationName) || memberIds.Count == 0 ||
            !DateTimeOffset.TryParse(expiresAt, out var expiresAtUtc) || expiresAtUtc <= DateTimeOffset.UtcNow)
            return false;

        var children = await GetAuthorizedChildrenAsync(userId, householdId, cancellationToken);
        return memberIds.IsSubsetOf(children.Select(member => member.MemberId).ToHashSet());
    }

    private bool HasExactResource(OpenIddictRequest request) =>
        request.GetResources().Count() == 1 &&
        string.Equals(request.GetResources().Single(), _options.Value.Resource, StringComparison.Ordinal);

    private static string? HiddenInput(string name, OpenIddictParameter? value)
    {
        var text = value?.ToString();
        return string.IsNullOrEmpty(text)
            ? null
            : $"<input type=\"hidden\" name=\"{name}\" value=\"{System.Net.WebUtility.HtmlEncode(text)}\">";
    }
}
