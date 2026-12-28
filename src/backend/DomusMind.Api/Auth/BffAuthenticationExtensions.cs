using System.Security.Claims;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace DomusMind.Api.Auth;

public static class BffAuthenticationExtensions
{
    public const string CookieScheme = "DomusMindBff";
    public const string PendingScheme = "DomusMindPending";
    public const string OidcScheme = "DomusMindOidc";

    public static bool IsEnabled(IHostEnvironment environment, IConfiguration configuration) =>
        configuration["Authentication:Mode"] == "oidc-bff" ||
        (environment.IsDevelopment() && configuration.GetValue<bool>("Bff:Enabled"));

    public static IServiceCollection AddDevelopmentBff(this IServiceCollection services, IConfiguration configuration)
        => AddBff(services, configuration, production: false);

    public static IServiceCollection AddBff(this IServiceCollection services, IConfiguration configuration, bool production)
    {
        var authority = configuration["Bff:Authority"];
        var clientId = configuration["Bff:ClientId"];
        if (string.IsNullOrWhiteSpace(authority) || string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException("Bff:Authority and Bff:ClientId are required for the development BFF.");

        var localAuthority = authority.StartsWith("http://localhost:", StringComparison.OrdinalIgnoreCase)
            || authority.StartsWith("http://127.0.0.1:", StringComparison.OrdinalIgnoreCase);
        if (!authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !localAuthority)
            throw new InvalidOperationException("The development BFF requires an HTTPS or loopback OIDC authority.");

        if (production && (localAuthority || string.IsNullOrWhiteSpace(configuration["Bff:ClientSecret"]) ||
            !Uri.TryCreate(configuration["Bff:Origin"], UriKind.Absolute, out var origin) ||
            origin.Scheme != "https" || origin.AbsolutePath != "/" || !string.IsNullOrEmpty(origin.UserInfo) || !string.IsNullOrEmpty(origin.Query) ||
            !string.IsNullOrEmpty(origin.Fragment)))
            throw new InvalidOperationException("Production BFF requires an HTTPS authority, confidential client and HTTPS Bff:Origin.");

        if (production &&
            ((string.IsNullOrWhiteSpace(configuration["ReverseProxy:KnownProxies"]) &&
              string.IsNullOrWhiteSpace(configuration["ReverseProxy:KnownIPNetworks"])) ||
             !(configuration["ReverseProxy:AllowedHosts"] ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                 .Contains(new Uri(configuration["Bff:Origin"]!).Host, StringComparer.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Production BFF requires explicit trusted proxy addresses and its canonical forwarded host.");

        var sessionLifetimeSeconds = configuration.GetValue("Bff:SessionLifetimeSeconds", 1800);
        if (sessionLifetimeSeconds is < 30 or > 2592000)
            throw new InvalidOperationException("Bff:SessionLifetimeSeconds must be between 30 and 2592000 seconds.");

        var sessionDirectory = configuration["Bff:SessionDirectory"];
        if (production && !string.IsNullOrWhiteSpace(sessionDirectory))
            services.AddSingleton<Microsoft.AspNetCore.Authentication.Cookies.ITicketStore>(provider =>
                new PersistentBffTicketStore(sessionDirectory,
                    provider.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>()));
        else
            services.AddSingleton<Microsoft.AspNetCore.Authentication.Cookies.ITicketStore, DevelopmentBffTicketStore>();
        services.AddOptions<CookieAuthenticationOptions>(CookieScheme)
            .Configure<Microsoft.AspNetCore.Authentication.Cookies.ITicketStore>((options, ticketStore) => options.SessionStore = ticketStore);

        services.AddOptions<CookieAuthenticationOptions>(PendingScheme)
            .Configure<Microsoft.AspNetCore.Authentication.Cookies.ITicketStore>((options, ticketStore) => options.SessionStore = ticketStore);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = CookieScheme;
            options.DefaultChallengeScheme = CookieScheme;
            options.DefaultSignInScheme = CookieScheme;
        })
        .AddCookie(CookieScheme, options =>
        {
            options.Cookie.Name = production ? "__Host-DomusMind" : "__Host-DomusMind-Dev";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";
            options.ExpireTimeSpan = TimeSpan.FromSeconds(sessionLifetimeSeconds);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            options.Events.OnValidatePrincipal = async context =>
            {
                if (production)
                {
                    var valid = Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var sessionUserId)
                        && int.TryParse(context.Principal?.FindFirstValue("session_version"), out var version)
                        && await context.HttpContext.RequestServices.GetRequiredService<IExternalIdentityAccess>()
                            .IsCurrentAsync(sessionUserId, version, context.HttpContext.RequestAborted);
                    if (!valid)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(CookieScheme);
                    }
                    return;
                }
                var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var users = context.HttpContext.RequestServices.GetRequiredService<IAuthUserRepository>();
                var user = Guid.TryParse(id, out var userId)
                    ? await users.FindByIdAsync(userId, context.HttpContext.RequestAborted)
                    : null;
                if (user is null || user.IsDisabled || user.MustChangePassword)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieScheme);
                }
            };
        })
        .AddCookie(PendingScheme, options =>
        {
            options.Cookie.Name = "__Host-DomusMind-Pending";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
            options.SlidingExpiration = false;
            options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
        })
        .AddOpenIdConnect(OidcScheme, options =>
        {
            options.Authority = authority;
            options.ClientId = clientId;
            options.ClientSecret = configuration["Bff:ClientSecret"];
            options.RequireHttpsMetadata = !localAuthority;
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.UsePkce = true;
            options.SaveTokens = false;
            if (production) options.MaxAge = TimeSpan.FromSeconds(sessionLifetimeSeconds);
            options.MapInboundClaims = false;
            // Pending tickets must retain the validated issuer through OIDC claim processing.
            options.ClaimActions.Clear();
            options.SignInScheme = CookieScheme;
            options.Scope.Clear();
            options.Scope.Add("openid");
            options.Scope.Add("profile");
            options.Scope.Add("email");
            options.Events.OnRedirectToIdentityProvider = context =>
            {
                if (production) context.ProtocolMessage.AcrValues = "2";
                if (context.Properties.Items.ContainsKey("switch_account")) context.ProtocolMessage.Prompt = "login";
                return Task.CompletedTask;
            };
            options.Events.OnTokenValidated = async context =>
            {
                if (production)
                {
                    var external = ExternalPrincipal.Read(context.Principal);
                    if (external is null || external.Issuer != authority || context.Principal?.FindFirstValue("acr") != "2")
                    {
                        context.Fail("The provider identity is invalid.");
                        return;
                    }
                    var access = context.HttpContext.RequestServices.GetRequiredService<IExternalIdentityAccess>();
                    var session = await access.FindAsync(external, context.HttpContext.RequestAborted)
                        ?? await access.ClaimAdministratorAsync(external, context.HttpContext.RequestAborted);
                    context.Principal = session is null ? ExternalPrincipal.Pending(external) : ExternalPrincipal.Session(session);
                    return;
                }
                var users = context.HttpContext.RequestServices.GetRequiredService<IAuthUserRepository>();
                var mappedPrincipal = context.Principal is null
                    ? null
                    : await DevelopmentBffIdentityMapper.MapAsync(
                        context.Principal,
                        configuration,
                        users,
                        context.HttpContext.RequestAborted);
                if (mappedPrincipal is null)
                    context.Fail("OIDC identity is not an approved development user with an active local account.");
                else
                    context.Principal = mappedPrincipal;
            };
            options.Events.OnTicketReceived = async context =>
            {
                if (production && context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier) is null)
                {
                    await context.HttpContext.SignOutAsync(CookieScheme);
                    await context.HttpContext.SignInAsync(PendingScheme, context.Principal!,
                        new AuthenticationProperties { IsPersistent = false, ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(5) });
                    context.HandleResponse();
                    context.Response.Redirect("/access");
                }
                else if (production)
                {
                    (context.Properties ??= new AuthenticationProperties()).IsPersistent = configuration.GetValue<bool>("Bff:RememberBrowser");
                    await context.HttpContext.SignOutAsync(PendingScheme);
                }
            };
            options.Events.OnRemoteFailure = context =>
            {
                context.HandleResponse();
                if (production) context.Response.Redirect("/login?error=identity");
                else context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToIdentityProviderForSignOut = context =>
            {
                context.ProtocolMessage.ClientId = clientId;
                return Task.CompletedTask;
            };
        });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = production ? "__Host-DomusMind-CSRF" : "DomusMind-Dev-CSRF";
            options.Cookie.SecurePolicy = production ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });
        return services;
    }
}
