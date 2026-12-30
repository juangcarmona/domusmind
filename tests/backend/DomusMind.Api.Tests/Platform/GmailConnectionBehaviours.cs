using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Platform.Agents.Gmail;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.WebUtilities;

namespace DomusMind.Api.Tests.Platform;

[Collection(ComposedAppCollection.Name)]
public sealed class GmailConnectionBehaviours(ComposedApp app)
{
    internal const string Callback = "https://app.example.test/settings/oauth/gmail/callback";
    private const string Route = "/api/personal/gmail/connections";

    [Fact]
    public async Task Consent_is_single_use_and_each_mailbox_belongs_only_to_its_adult_owner()
    {
        var home = await Household.CreateAsync(app);
        var owner = home.Adult.Client;
        var other = home.Manager.Client;
        var original = await owner.GetFromJsonAsync<GmailMailboxResponse[]>(Route);
        Assert.Empty(original!);
        var connected = new List<GmailMailboxResponse>();

        for (var index = 0; index < 3; index++)
        {
            var authorize = await owner.GetFromJsonAsync<GmailAuthorizationResponse>(
                QueryHelpers.AddQueryString(Route + "/auth-url", "redirectUri", Callback));
            var query = QueryHelpers.ParseQuery(new Uri(authorize!.AuthorizationUrl).Query);
            Assert.Equal("S256", query["code_challenge_method"].ToString());
            Assert.Contains(GmailOAuthClient.ReadScope, query["scope"].ToString().Split(' '));
            var consent = new ConnectGmailRequest(Guid.NewGuid().ToString("N"), query["state"].ToString(), Callback);

            using var refused = await other.PostAsJsonAsync(Route, consent);
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            using var accepted = await owner.PostAsJsonAsync(Route, consent);
            accepted.EnsureSuccessStatusCode();
            connected.Add((await accepted.Content.ReadFromJsonAsync<GmailMailboxResponse>())!);
            using var replayed = await owner.PostAsJsonAsync(Route, consent);
            Assert.Equal(HttpStatusCode.BadRequest, replayed.StatusCode);
        }

        Assert.Equal(3, connected.Select(mailbox => mailbox.Address).Distinct().Count());
        Assert.Empty((await other.GetFromJsonAsync<GmailMailboxResponse[]>(Route))!);
        using var denied = await other.DeleteAsync($"{Route}/{connected[0].ConnectionId}");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        using var disconnected = await owner.DeleteAsync($"{Route}/{connected[0].ConnectionId}");
        Assert.Equal(HttpStatusCode.NoContent, disconnected.StatusCode);
        var remaining = (await owner.GetFromJsonAsync<GmailMailboxResponse[]>(Route))!;
        Assert.Equal(connected.Skip(1).Select(mailbox => mailbox.Address).Order(),
            remaining.Select(mailbox => mailbox.Address));
    }

    internal sealed class Wire : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath == "/token")
            {
                var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
                var code = form["code"].ToString();
                if (code.Length != 32 || form["code_verifier"].ToString().Length != 43)
                    return new HttpResponseMessage(HttpStatusCode.BadRequest);
                return Ok(new { access_token = code, refresh_token = "refresh-" + code, token_type = "Bearer",
                    scope = $"openid {GmailOAuthClient.ReadScope}" });
            }

            if (request.RequestUri.AbsolutePath == "/v1/userinfo")
            {
                var subject = request.Headers.Authorization!.Parameter!;
                return Ok(new { sub = subject, email = $"{subject}@example.test", email_verified = true });
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }

        private static HttpResponseMessage Ok(object body) =>
            new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
    }
}
