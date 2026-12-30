using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Agents.Host.Tests;

public sealed class PersonalMailExecutionTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const string Source = "https://mail.google.com/mail/u/0/#all/insurance";
    private const string Callback = "https://app.example.test/settings/oauth/gmail/callback";
    private const string Mailboxes = "/api/personal/gmail/connections";

    [Fact]
    public async Task Private_mail_agent_uses_scoped_Gmail_tools_and_returns_a_source_link()
    {
        const string answer = "Gema reviewed your policy. " + Source;
        var modelRequests = new ConcurrentQueue<JsonElement>();
        var connectionId = Guid.Empty;
        var model = new ScriptedModel
        {
            ChatScript = (request, _) =>
            {
                modelRequests.Enqueue(request.Clone());
                var modelId = request.GetProperty("model").GetString()!;
                var outputs = request.GetProperty("messages").EnumerateArray().Count(message =>
                    message.GetProperty("role").GetString() == "tool");
                return Task.FromResult(outputs switch
                {
                    0 => ScriptedModel.ToolCalls(modelId, [(GmailTools.Search, JsonSerializer.Serialize(
                        new { query = "from:gema@example.test insurance", connectionId = (Guid?)null, pageToken = (string?)null }))]),
                    1 => ScriptedModel.ToolCalls(modelId, [(GmailTools.Read, JsonSerializer.Serialize(
                        new { connectionId, threadId = "insurance" }))]),
                    _ => ScriptedModel.Text(modelId, answer),
                });
            },
        };

        await using var trip = await CoordinationTrip.StartAsync(database, model, settings: new()
        {
            ["Gmail:ClientId"] = "fixture",
            ["Gmail:ClientSecret"] = "fixture",
            ["Gmail:AllowedRedirectUris:0"] = Callback,
        }, configure: services =>
        {
            services.AddHttpClient("GmailOAuthClient").ConfigurePrimaryHttpMessageHandler(() => new MailWire());
            services.AddHttpClient("GmailReadClient").ConfigurePrimaryHttpMessageHandler(() => new MailWire());
        });

        var authorize = await trip.Member.GetFromJsonAsync<GmailAuthorizationResponse>(
            QueryHelpers.AddQueryString(Mailboxes + "/auth-url", "redirectUri", Callback));
        var state = QueryHelpers.ParseQuery(new Uri(authorize!.AuthorizationUrl).Query)["state"].ToString();
        using var connected = await trip.Member.PostAsJsonAsync(Mailboxes, new ConnectGmailRequest("fixture-code", state, Callback));
        connected.EnsureSuccessStatusCode();
        connectionId = (await connected.Content.ReadFromJsonAsync<GmailMailboxResponse>())!.ConnectionId;

        using var created = await trip.Member.PostAsJsonAsync("/api/agents/personal-drafts",
            new SavePersonalAgentDraft("Insurance mail", "Review insurance replies.", null, AgentType: GmailTools.AgentType));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        var route = $"/api/agents/personal/{draft.Id}";
        using var confirmed = await trip.Member.PostAsJsonAsync($"{route}/confirmation", new ConfirmPersonalAgent(draft.Revision, true));
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);
        using var sent = await trip.Member.PostAsJsonAsync($"{route}/chat",
            new NewPersonalAgentMessage("Did Gema reply about insurance?", Guid.NewGuid(), draft.Revision));
        Assert.Equal(HttpStatusCode.Accepted, sent.StatusCode);

        await trip.StartHostAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        PersonalAgentTurn turn;
        do
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), timeout.Token);
            var view = (await trip.Member.GetFromJsonAsync<PersonalAgentChatView>($"{route}/chat", timeout.Token))!;
            turn = Assert.Single(view.Turns);
        } while (turn.Status is "queued" or "claimed");

        Assert.Equal("completed", turn.Status);
        Assert.Equal(answer, turn.Answer);
        var calls = modelRequests.ToArray();
        Assert.Equal(3, calls.Length);
        Assert.Equal(new[] { GmailTools.Read, GmailTools.Search }, calls[0].GetProperty("tools").EnumerateArray()
            .Select(tool => tool.GetProperty("function").GetProperty("name").GetString()).Order());
        Assert.Contains("fixture@example.test", calls[1].GetProperty("messages").ToString());
        var messages = calls[2].GetProperty("messages").ToString();
        Assert.Contains("I reviewed your policy.", messages);
        Assert.DoesNotContain("private attachment description", messages);
    }

    private sealed class MailWire : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            switch (request.RequestUri!.Host)
            {
                case "oauth2.googleapis.com":
                    return Ok(new { access_token = "fixture", refresh_token = "refresh-fixture", token_type = "Bearer",
                        scope = "openid https://www.googleapis.com/auth/gmail.readonly" });
                case "openidconnect.googleapis.com":
                    return Ok(new { sub = "fixture-subject", email = "fixture@example.test", email_verified = true });
                case "gmailmcp.googleapis.com":
                    using (var call = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)))
                    {
                        var thread = new
                        {
                            id = "insurance", viewUrl = Source, messageCount = 1,
                            messages = new[] { new { id = "reply", plaintextBody = "I reviewed your policy.",
                                attachments = new[] { new { filename = "private attachment description" } } } },
                        };
                        var result = call.RootElement.GetProperty("params").GetProperty("name").GetString() switch
                        {
                            "search_threads" => (object)new { threads = new[] { thread } },
                            "get_thread" => thread,
                            _ => throw new InvalidOperationException("Unexpected mail tool"),
                        };
                        return Ok(new { jsonrpc = "2.0", id = 1, result = new { structuredContent = result } });
                    }
                default:
                    throw new InvalidOperationException("Unexpected provider");
            }
        }

        private static HttpResponseMessage Ok(object body) =>
            new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
    }
}
