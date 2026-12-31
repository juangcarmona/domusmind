using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using DomusMind.Api.Auth;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Family.Behaviours;

/// <summary>An account at the identity provider.</summary>
internal sealed record ProviderAccount(string Subject, string Email, bool EmailVerified = true);

/// <summary>
/// An installation in Production, where people enter through an OIDC provider. The provider itself is replaced: a test hands over
/// the validated identity, and the event of the application decides what that identity may do and which cookie it gets.
/// </summary>
internal sealed class ProviderInstallation(WebApplicationFactory<ProductionOriginBoundary> host) : IAsyncDisposable
{
    private const string Origin = "https://app.example.test";
    private const string Issuer = "https://identity.example.test";
    public static readonly ProviderAccount Ana = new("ana", "ana@example.test");

    public static async Task<ProviderInstallation> StartAsync(ComposedApp app) => new(await app.StartProductionAsync());

    /// <summary>An installation whose first administrator, Ana, has already created her household.</summary>
    public static async Task<(ProviderInstallation Installation, Browser Ana, Guid Family)> WithHouseholdAsync(ComposedApp app)
    {
        var installation = await StartAsync(app);
        (await installation.SetUpAsync(Ana.Email, ComposedApp.SetupToken)).EnsureSuccessStatusCode();
        var ana = await installation.SignInAsync(Ana);
        using var created = await ana.SendAsync(HttpMethod.Post, "/api/families", new CreateFamilyRequest("The Garcias", "en"));
        created.EnsureSuccessStatusCode();
        var family = (await created.Content.ReadFromJsonAsync<CreateFamilyResponse>())!.FamilyId;
        (await ana.SendAsync(HttpMethod.Post, $"/api/families/{family}/onboarding", new CompleteOnboardingRequest("Ana", null, null))).EnsureSuccessStatusCode();
        return (installation, ana, family);
    }

    public Task<HttpResponseMessage> SetUpAsync(string email, string? token)
    {
        var visitor = new Browser(NewClient(), []);
        return visitor.SendAsync(HttpMethod.Post, "/api/setup/initialize", new { email }, token);
    }

    /// <summary>The sign-in of the application for an identity that the provider has just confirmed.</summary>
    public async Task<Browser> SignInAsync(ProviderAccount account)
    {
        using var scope = host.Services.CreateScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get(BffAuthenticationExtensions.OidcScheme);
        var scheme = (await scope.ServiceProvider.GetRequiredService<IAuthenticationSchemeProvider>().GetSchemeAsync(BffAuthenticationExtensions.OidcScheme))!;
        var confirmed = new ClaimsPrincipal(new ClaimsIdentity(
            [new("iss", Issuer), new("sub", account.Subject), new("email", account.Email), new("email_verified", account.EmailVerified ? "true" : "false"), new("acr", "2")],
            "provider"));
        var context = new TokenValidatedContext(http, scheme, options, confirmed, new AuthenticationProperties());
        await options.Events.TokenValidated(context);

        context.Result?.Failure.Should().BeNull();
        var principal = context.Principal!;
        return new Browser(NewClient(), [await CookieAsync(scope.ServiceProvider, principal.Identity!.AuthenticationType!, principal)]);
    }

    private static async Task<string> CookieAsync(IServiceProvider services, string scheme, ClaimsPrincipal principal)
    {
        var options = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
        var now = DateTimeOffset.UtcNow;
        var ticket = new AuthenticationTicket(principal, new AuthenticationProperties { IssuedUtc = now, ExpiresUtc = now.AddMinutes(30) }, scheme);
        var key = await options.SessionStore!.StoreAsync(ticket);
        var reference = new ClaimsPrincipal(new ClaimsIdentity([new("Microsoft.AspNetCore.Authentication.Cookies-SessionId", key)], options.ClaimsIssuer ?? scheme));
        return $"{options.Cookie.Name}={options.TicketDataFormat.Protect(new AuthenticationTicket(reference, null, scheme))}";
    }

    /// <summary>A service of the application, to configure what an installation would set before it starts.</summary>
    public T Service<T>() where T : notnull => host.Services.GetRequiredService<T>();

    private HttpClient NewClient() =>
        host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(Origin), AllowAutoRedirect = false, HandleCookies = false });

    public ValueTask DisposeAsync() => host.DisposeAsync();

    /// <summary>A browser that keeps its cookies and sends the token against forged requests.</summary>
    internal sealed class Browser(HttpClient client, List<string> cookies)
    {
        public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, string? setupToken = null)
        {
            var request = new HttpRequestMessage(method, path);
            if (method != HttpMethod.Get)
            {
                request.Headers.Add("Origin", Origin);
                request.Headers.Add("X-CSRF-TOKEN", await TokenAsync(path == "/api/access/accept" ? "/api/access/csrf" : "/api/session/csrf"));
            }

            if (setupToken is not null) request.Headers.Add("X-Setup-Token", setupToken);
            if (body is not null) request.Content = JsonContent.Create(body);
            return await SendAsync(request);
        }

        public Task<HttpResponseMessage> GetAsync(string path) => SendAsync(HttpMethod.Get, path);

        /// <summary>The identifier of the account that is signed in.</summary>
        public async Task<Guid> AccountAsync()
        {
            using var response = await GetAsync("/api/auth/me");
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userId").GetGuid();
        }

        public async Task<MemberDirectoryItemResponse[]> PeopleAsync(Guid family)
        {
            using var response = await GetAsync($"/api/families/{family}/members");
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<MemberDirectoryItemResponse[]>(Household.Json))!;
        }

        public async Task<Guid> AddAsync(Guid family, string name, string role = "Adult", bool manager = false)
        {
            using var response = await SendAsync(HttpMethod.Post, $"/api/families/{family}/members", new AddMemberRequest(name, role, null, manager));
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<AddMemberResponse>())!.MemberId;
        }

        public Task<HttpResponseMessage> InviteAsync(Guid family, Guid person, string email) =>
            SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{person}/access-invitation", new { email });

        /// <summary>Invites a person and returns the secret of the link.</summary>
        public async Task<string> InvitationAsync(Guid family, Guid person, string email)
        {
            using var response = await InviteAsync(family, person, email);
            response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            var path = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("path").GetString()!;
            path.Should().StartWith("/access#");
            return path["/access#".Length..];
        }

        public Task<HttpResponseMessage> RevokeAsync(Guid family, Guid person) =>
            SendAsync(HttpMethod.Delete, $"/api/families/{family}/members/{person}/access-invitation");

        public Task<HttpResponseMessage> AcceptAsync(string token) => SendAsync(HttpMethod.Post, "/api/access/accept", new { token });

        private async Task<string> TokenAsync(string path)
        {
            using var response = await SendAsync(new HttpRequestMessage(HttpMethod.Get, path));
            return response.IsSuccessStatusCode ? (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()! : "none";
        }

        private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
        {
            if (cookies.Count > 0) request.Headers.Add("Cookie", string.Join("; ", cookies));
            var response = await client.SendAsync(request);
            foreach (var set in response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [])
            {
                var pair = set.Split(';')[0];
                cookies.RemoveAll(cookie => cookie.StartsWith(pair[..(pair.IndexOf('=') + 1)], StringComparison.Ordinal));
                if (!pair.EndsWith('=')) cookies.Add(pair);
            }

            return response;
        }
    }
}
