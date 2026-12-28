using Microsoft.Extensions.Configuration;
using DomusMind.Api.Auth;
using DomusMind.Api.Controllers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Auth;

public sealed class BffRequestBoundaryTests
{
    [Fact]
    public async Task EndpointAntiforgeryFilterStillRejectsMissingTokenAfterMiddlewareDefersValidation()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(CsrfContractController).Assembly);
        builder.Services.AddAntiforgery();
        await using var app = builder.Build();
        app.UseRouting();
        app.UseMiddleware<BffRequestBoundary>();
        app.MapControllers();
        await app.StartAsync();
        var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/csrf-contract");
        request.Headers.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        var response = await client.SendAsync(request);
        Assert.Equal(400, (int)response.StatusCode);
    }

    [Theory]
    [InlineData(typeof(PersonalAgentChatsController), "/api/agents/personal/09a8ebe5-9ec7-4894-8e23-d0e075692ef8/confirmation")]
    [InlineData(typeof(PersonalAgentChatsController), "/api/agents/personal/09a8ebe5-9ec7-4894-8e23-d0e075692ef8/chat")]
    [InlineData(typeof(PersonalAgentChatsController), "/api/agents/personal/09a8ebe5-9ec7-4894-8e23-d0e075692ef8/availability")]
    [InlineData(typeof(PersonalAgentDraftsController), "/api/agents/personal-drafts")]
    public async Task PrivateAgentMutationsRequireTheSameOriginBrowserToken(Type controller, string path)
    {
        Assert.True(Attribute.IsDefined(controller, typeof(ValidateBffAntiForgeryTokenAttribute)));
        var context = Context("POST", path, "https://other.test");
        await Boundary().InvokeAsync(context, new FakeAntiforgery(true));
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/api/agent/token", 204)]
    [InlineData("/api/agent/work/claim", 204)]
    [InlineData("/api/agent-requests", 403)]
    [InlineData("/api/agentx/token", 403)]
    public async Task OnlyTheAgentHostRoutesSkipTheBrowserTokenBecauseTheyCarryNoCookie(string path, int expected)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        await using var app = builder.Build();
        app.UseMiddleware<BffRequestBoundary>();
        app.MapPost("/{**path}", () => Results.NoContent());
        await app.StartAsync();

        using var client = app.GetTestClient();
        using var response = await client.PostAsync(path, null);
        Assert.Equal(expected, (int)response.StatusCode);
    }

    [Theory]
    [InlineData(false, false, 204)]
    [InlineData(true, false, 403)]
    [InlineData(true, true, 204)]
    public async Task MarkedEndpointValidatesTheBrowserTokenAndPreservesBearerEntryPoints(bool bff, bool sendToken, int expected)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Mode"] = bff ? "oidc-bff" : "local-jwt",
        });
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(CsrfContractController).Assembly);
        builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        await using var app = builder.Build();
        app.UseRouting();
        if (bff) app.UseMiddleware<BffRequestBoundary>();
        app.MapControllers();
        app.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
            Results.Text(antiforgery.GetAndStoreTokens(context).RequestToken!));
        await app.StartAsync();

        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/csrf-contract-bff");
        if (bff) request.Headers.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        if (sendToken)
        {
            var token = await client.GetAsync("/csrf");
            request.Headers.Add("X-CSRF-TOKEN", await token.Content.ReadAsStringAsync());
            request.Headers.Add("Cookie", Assert.Single(token.Headers.GetValues("Set-Cookie")).Split(';', 2)[0]);
        }

        using var response = await client.SendAsync(request);
        Assert.Equal(expected, (int)response.StatusCode);
        if (expected == 403)
            Assert.Contains("csrf_rejected", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("/api/families/fixture/members/fixture/PROVISION-ACCESS/")]
    [InlineData("/api/families/fixture/members/fixture/REGENERATE-PASSWORD//")]
    [InlineData("/api/families/fixture/MEMBERS/INVITE/")]
    [InlineData("/api/families/fixture/members/fixture/LINK-ACCOUNT/")]
    public async Task ProductionCannotBypassRemovedPasswordRoutesWithCaseOrTrailingSlashes(string path)
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Authentication:Mode"] = "oidc-bff" }).Build();
        var context = Context("POST", path, "https://domusmind.test");
        await Boundary().InvokeAsync(context, new FakeAntiforgery(true), configuration);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/refresh")]
    [InlineData("/api/auth/logout")]
    [InlineData("/api/auth/change-password")]
    public async Task TokenEndpointsAreUnavailable(string path)
    {
        var context = Context("POST", path, "https://domusmind.test");
        await Boundary().InvokeAsync(context, new FakeAntiforgery(true));
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/api/families", "https://other.test", true)]
    [InlineData("/api/families", "https://domusmind.test", false)]
    [InlineData("/api/families", "", true)]
    [InlineData("/api/families/00000000-0000-0000-0000-000000000001/assets", "https://domusmind.test", false)]
    public async Task MutationRejectsInvalidOriginOrToken(string path, string origin, bool validToken)
    {
        var context = Context("POST", path, origin);
        await Boundary().InvokeAsync(context, new FakeAntiforgery(validToken));
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("/api/families")]
    [InlineData("/api/families/00000000-0000-0000-0000-000000000001/assets")]
    public async Task ValidSameOriginMutationReachesController(string path)
    {
        var context = Context("POST", path, "https://domusmind.test");
        await Boundary().InvokeAsync(context, new FakeAntiforgery(true));
        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
    }

    [Fact]
    public async Task MutationAcceptsAValidFormRequestToken()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddDataProtection();
        builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

        await using var app = builder.Build();
        app.UseMiddleware<BffRequestBoundary>();
        app.MapGet("/csrf", (HttpContext context, IAntiforgery antiforgery) =>
            Results.Text(antiforgery.GetAndStoreTokens(context).RequestToken!));
        app.MapPost("/api/families", () => Results.NoContent());
        await app.StartAsync();

        var client = app.GetTestClient();
        var tokenResponse = await client.GetAsync("/csrf");
        var requestToken = await tokenResponse.Content.ReadAsStringAsync();
        var cookie = Assert.Single(tokenResponse.Headers.GetValues("Set-Cookie")).Split(';', 2)[0];
        using var mutation = new HttpRequestMessage(HttpMethod.Post, "/api/families")
        {
            Content = new FormUrlEncodedContent(
                [new KeyValuePair<string, string>("__RequestVerificationToken", requestToken)]),
        };
        mutation.Headers.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        mutation.Headers.Add("Cookie", cookie);

        var response = await client.SendAsync(mutation);

        Assert.Equal(StatusCodes.Status204NoContent, (int)response.StatusCode);
    }

    [Fact]
    public async Task ReadDoesNotRequireRequestToken()
    {
        var context = Context("GET", "/api/families", "");
        await Boundary().InvokeAsync(context, new FakeAntiforgery(false));
        Assert.Equal(StatusCodes.Status204NoContent, context.Response.StatusCode);
    }

    private static BffRequestBoundary Boundary() => new(context =>
    {
        context.Response.StatusCode = StatusCodes.Status204NoContent;
        return Task.CompletedTask;
    });

    private static DefaultHttpContext Context(string method, string path, string origin)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("domusmind.test");
        context.Request.Headers.Origin = origin;
        context.Response.Body = new MemoryStream();
        return context;
    }

    private sealed class FakeAntiforgery(bool valid) : IAntiforgery
    {
        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext context) => throw new NotSupportedException();
        public AntiforgeryTokenSet GetTokens(HttpContext context) => throw new NotSupportedException();
        public Task<bool> IsRequestValidAsync(HttpContext context) => Task.FromResult(valid);
        public void SetCookieTokenAndHeader(HttpContext context) => throw new NotSupportedException();
        public Task ValidateRequestAsync(HttpContext context) => throw new NotSupportedException();
    }
}

[Microsoft.AspNetCore.Mvc.ApiController]
public sealed class CsrfContractController : Microsoft.AspNetCore.Mvc.ControllerBase
{
    [Microsoft.AspNetCore.Mvc.HttpPost("api/csrf-contract")]
    [Microsoft.AspNetCore.Mvc.ValidateAntiForgeryToken]
    public Microsoft.AspNetCore.Mvc.IActionResult Submit() => NoContent();

    [Microsoft.AspNetCore.Mvc.HttpPost("api/csrf-contract-bff")]
    [ValidateBffAntiForgeryToken]
    public Microsoft.AspNetCore.Mvc.IActionResult SubmitBff() => NoContent();
}
