using DomusMind.Api.Auth;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace DomusMind.Api.Tests.Auth;

public sealed class BffAuthenticationConfigurationTests
{
    [Theory]
    [InlineData("", "home.example.invalid")]
    [InlineData("127.0.0.1", "*")]
    [InlineData("127.0.0.1", "another.example.invalid")]
    public void ProductionRejectsImplicitProxyTrustOrMissingCanonicalForwardedHost(string proxies, string hosts)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bff:Authority"] = "https://identity.example.invalid/realms/household", ["Bff:ClientId"] = "household-web",
            ["Bff:ClientSecret"] = "fixture-private-secret", ["Bff:Origin"] = "https://home.example.invalid",
            ["ReverseProxy:KnownProxies"] = proxies, ["ReverseProxy:AllowedHosts"] = hosts,
        }).Build();
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddBff(configuration, production: true));
    }

    [Fact]
    public void MemberAccessStatusUsesTheWebContractsNamedStates()
    {
        Assert.Equal("\"InvitedOrProvisioned\"", System.Text.Json.JsonSerializer.Serialize(
            DomusMind.Contracts.Family.MemberAccessStatus.InvitedOrProvisioned));
        Assert.Equal("\"Disabled\"", System.Text.Json.JsonSerializer.Serialize(
            DomusMind.Contracts.Family.MemberAccessStatus.Disabled));
    }

    [Theory]
    [InlineData("http://localhost:8180/realms/test", "private-secret", "https://home.example.invalid")]
    [InlineData("https://identity.example.invalid/realms/test", "", "https://home.example.invalid")]
    [InlineData("https://identity.example.invalid/realms/test", "private-secret", "http://home.example.invalid")]
    public void ProductionRejectsLoopbackAuthorityMissingSecretOrInsecureOrigin(string authority, string secret, string origin)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bff:Authority"] = authority, ["Bff:ClientId"] = "household-web",
            ["Bff:ClientSecret"] = secret, ["Bff:Origin"] = origin,
        }).Build();
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddBff(configuration, production: true));
    }

    [Fact]
    public void ProductionUsesSeparateHostCookiesAndServerHeldPendingTickets()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bff:Authority"] = "https://identity.example.invalid/realms/household", ["Bff:ClientId"] = "household-web",
            ["Bff:ClientSecret"] = "fixture-private-secret", ["Bff:Origin"] = "https://home.example.invalid",
            ["ReverseProxy:KnownProxies"] = "127.0.0.1", ["ReverseProxy:AllowedHosts"] = "home.example.invalid",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging(); services.AddDataProtection(); services.AddBff(configuration, production: true);
        using var provider = services.BuildServiceProvider();
        var cookies = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>();
        var cookie = cookies.Get(BffAuthenticationExtensions.CookieScheme);
        var pending = cookies.Get(BffAuthenticationExtensions.PendingScheme);
        Assert.Equal("__Host-DomusMind", cookie.Cookie.Name);
        Assert.Equal("__Host-DomusMind-Pending", pending.Cookie.Name);
        Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.True(pending.Cookie.HttpOnly);
        Assert.NotNull(pending.SessionStore);
        Assert.False(cookie.SlidingExpiration);
        Assert.Equal(TimeSpan.FromMinutes(5), pending.ExpireTimeSpan);
        var oidc = provider.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get(BffAuthenticationExtensions.OidcScheme);
        Assert.False(oidc.SaveTokens);
        Assert.True(oidc.UsePkce);
        Assert.Equal(TimeSpan.FromMinutes(30), oidc.MaxAge);
        var csrf = provider.GetRequiredService<IOptions<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>>().Value;
        Assert.Equal("__Host-DomusMind-CSRF", csrf.Cookie.Name);
        Assert.Equal(CookieSecurePolicy.Always, csrf.Cookie.SecurePolicy);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(28800)]
    [InlineData(2592000)]
    public void ProductionAlignsAuthenticationAgeWithTheConfiguredBoundedSession(int seconds)
    {
        var configuration = ProductionConfiguration(seconds);
        var services = new ServiceCollection();
        services.AddLogging(); services.AddDataProtection(); services.AddBff(configuration, production: true);
        using var provider = services.BuildServiceProvider();
        var cookie = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(BffAuthenticationExtensions.CookieScheme);
        var oidc = provider.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(BffAuthenticationExtensions.OidcScheme);
        Assert.Equal(TimeSpan.FromSeconds(seconds), cookie.ExpireTimeSpan);
        Assert.Equal(TimeSpan.FromSeconds(seconds), oidc.MaxAge);
        Assert.False(cookie.SlidingExpiration);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, cookie.Cookie.SecurePolicy);
        Assert.False(oidc.SaveTokens);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    [InlineData(2592001)]
    public void ProductionRejectsUnboundedOrExcessiveSessionDurations(int seconds)
    {
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddBff(ProductionConfiguration(seconds), production: true));
    }

    private static IConfiguration ProductionConfiguration(int seconds) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bff:Authority"] = "https://identity.example.invalid/realms/household", ["Bff:ClientId"] = "household-web",
            ["Bff:ClientSecret"] = "fixture-private-secret", ["Bff:Origin"] = "https://home.example.invalid",
            ["ReverseProxy:KnownProxies"] = "127.0.0.1", ["ReverseProxy:AllowedHosts"] = "home.example.invalid",
            ["Bff:SessionLifetimeSeconds"] = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture),
        }).Build();

    [Fact]
    public void OidcUsesAuthorizationCodePkceAndDoesNotSaveProviderTokens()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Bff:Authority"] = "http://localhost:8180/realms/domusmind-dev",
                ["Bff:ClientId"] = "domusmind-dev",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddDevelopmentBff(configuration);
        using var provider = services.BuildServiceProvider();

        var oidc = provider.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(BffAuthenticationExtensions.OidcScheme);
        var cookie = provider.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(BffAuthenticationExtensions.CookieScheme);

        Assert.Equal(OpenIdConnectResponseType.Code, oidc.ResponseType);
        Assert.True(oidc.UsePkce);
        Assert.False(oidc.SaveTokens);
        Assert.Equal("__Host-DomusMind-Dev", cookie.Cookie.Name);
        Assert.True(cookie.Cookie.HttpOnly);
        Assert.Equal(SameSiteMode.Lax, cookie.Cookie.SameSite);
        Assert.NotNull(cookie.SessionStore);
        var csrf = provider.GetRequiredService<IOptions<Microsoft.AspNetCore.Antiforgery.AntiforgeryOptions>>().Value;
        Assert.Equal("DomusMind-Dev-CSRF", csrf.Cookie.Name);
        Assert.Equal(CookieSecurePolicy.SameAsRequest, csrf.Cookie.SecurePolicy);
    }
}
