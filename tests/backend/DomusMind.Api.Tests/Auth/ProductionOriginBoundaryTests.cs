using DomusMind.Api.Auth;
using DomusMind.Node.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Api.Tests.Auth;

public sealed class ProductionOriginBoundaryTests
{
    [Theory]
    [InlineData("https", 8443, true, "/node/claim", 8443, 204)]
    [InlineData("https", 8080, true, "/node/claim", 8443, 421)]
    [InlineData("https", 8443, false, "/node/claim", 8443, 421)]
    [InlineData("http", 8443, true, "/node/claim", 8443, 421)]
    [InlineData("https", 8443, true, "/node-elsewhere", 8443, 421)]
    [InlineData("https", 8443, true, "/api/operation/nodes", 8443, 421)]
    [InlineData("https", 8443, true, "/node/claim", 0, 421)]
    public async Task Only_the_configured_certificate_transport_can_use_a_node_origin(
        string scheme, int localPort, bool certificatePresent, string path, int configuredPort, int expected)
    {
        using var ca = TestCa.Create("Origin qualification CA");
        using var certificate = ca.IssueClient("node-a");
        var context = Context(scheme, "192.0.2.10:8443", path);
        context.Connection.LocalPort = localPort;
        context.Connection.ClientCertificate = certificatePresent ? certificate : null;
        context.Request.Headers["X-Forwarded-Port"] = "8443";
        await Boundary("Operation:NodeEndpoint:Port", configuredPort.ToString()).InvokeAsync(context);
        Assert.Equal(expected, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/oauth/authorize")]
    [InlineData("/oauth/token")]
    [InlineData("/oauth/grants")]
    [InlineData("/oauth/revoke-consent")]
    [InlineData("/oauth/herd-grant")]
    [InlineData("/signin-oidc")]
    [InlineData("/.well-known/oauth-authorization-server")]
    [InlineData("/.well-known/oauth-protected-resource/mcp")]
    [InlineData("/.well-known/jwks")]
    [InlineData("/mcp/")]
    public async Task PrivateIssuerAllowsOnlyTheDelegatedTransportAndLogin(string path)
    {
        var context = Context("https", "192.168.0.2", path);
        await Boundary().InvokeAsync(context);
        Assert.Equal(204, context.Response.StatusCode);
        Assert.Equal("no-referrer", context.Response.Headers["Referrer-Policy"]);
        Assert.Equal("no-store", context.Response.Headers.CacheControl);
    }

    [Theory]
    [InlineData("/api/families")]
    [InlineData("/api/auth/login")]
    [InlineData("/api/system/setup")]
    [InlineData("/bff/login")]
    [InlineData("/oauth/anything")]
    [InlineData("/mcp-admin")]
    [InlineData("/")]
    public async Task PrivateIssuerDoesNotExposeApplicationOrUnknownEndpoints(string path)
    {
        var context = Context("https", "192.168.0.2", path);
        await Boundary().InvokeAsync(context);
        Assert.Equal(421, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("http", "192.168.0.2")]
    [InlineData("https", "192.168.0.3")]
    [InlineData("https", "192.168.0.2:8443")]
    [InlineData("https", "192.168.0.2.example.test")]
    [InlineData("http", "domusmind.test")]
    public async Task WrongTransportOrAuthorityIsDenied(string scheme, string host)
    {
        var context = Context(scheme, host, "/oauth/authorize");
        await Boundary().InvokeAsync(context);
        Assert.Equal(421, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("Mcp:OAuth:Enabled", "false")]
    [InlineData("Mcp:OAuth:HerdOnly", "false")]
    [InlineData("Mcp:RequireOAuth", "false")]
    [InlineData("Mcp:Capabilities:HouseholdReadOnly", "false")]
    [InlineData("Mcp:Capabilities:HouseholdWrites", "true")]
    [InlineData("Mcp:OAuth:Issuer", "http://192.168.0.2/")]
    [InlineData("Mcp:OAuth:Issuer", "https://8.8.8.8/")]
    [InlineData("Mcp:OAuth:Issuer", "https://192.168.0.2/extra/")]
    [InlineData("Mcp:OAuth:Resource", "https://other.test/mcp")]
    [InlineData("Mcp:OAuth:Resource", "https://192.168.0.2/mcp#fragment")]
    [InlineData("Mcp:OAuth:Resource", "https://user@192.168.0.2/mcp")]
    public async Task MissingOrBroaderConfigurationCannotOpenThePrivateOrigin(string key, string value)
    {
        var context = Context("https", "192.168.0.2", "/mcp");
        await Boundary(key, value).InvokeAsync(context);
        Assert.Equal(421, context.Response.StatusCode);
    }

    [Fact]
    public async Task ExistingApplicationOriginAndHealthProbeRemainAvailable()
    {
        var application = Context("https", "domusmind.test", "/api/families");
        await Boundary().InvokeAsync(application);
        Assert.Equal(204, application.Response.StatusCode);
        Assert.Equal("same-origin", application.Response.Headers["Referrer-Policy"]);
        var health = Context("http", "localhost", "/api/system/ping");
        await Boundary().InvokeAsync(health);
        Assert.Equal(204, health.Response.StatusCode);
    }

    private static DefaultHttpContext Context(string scheme, string host, string path)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        context.Request.Path = path;
        return context;
    }

    private static ProductionOriginBoundary Boundary(string? key = null, string? value = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["Bff:Origin"] = "https://domusmind.test",
            ["Mcp:OAuth:Enabled"] = "true",
            ["Mcp:OAuth:HerdOnly"] = "true",
            ["Mcp:RequireOAuth"] = "true",
            ["Mcp:Capabilities:HouseholdReadOnly"] = "true",
            ["Mcp:OAuth:Issuer"] = "https://192.168.0.2/",
            ["Mcp:OAuth:Resource"] = "https://192.168.0.2/mcp",
        };
        if (key is not null) values[key] = value;
        return new ProductionOriginBoundary(context =>
        {
            context.Response.StatusCode = 204;
            return Task.CompletedTask;
        }, new ConfigurationBuilder().AddInMemoryCollection(values).Build());
    }
}
