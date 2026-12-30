using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Agents.Gmail;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed partial class PersonalAgentDraftTests
{
    [Fact]
    public async Task Private_mail_work_searches_only_owned_mailboxes_and_loses_access_on_disconnect()
    {
        await using var host = await StartAsync(new Roster(), settings: new()
        {
            ["Gmail:ClientId"] = "fixture",
            ["Gmail:ClientSecret"] = "fixture",
            ["Gmail:AllowedRedirectUris:0"] = GmailConnectionBehaviours.Callback,
        }, extraServices: services =>
        {
            services.AddDataProtection();
            services.AddHttpClient<GmailOAuthClient>().ConfigurePrimaryHttpMessageHandler(() => new AgentMailWire());
            services.AddHttpClient<GmailReadClient>().ConfigurePrimaryHttpMessageHandler(() => new AgentMailWire());
        });

        var owner = AgentApiHost.Brian;
        var types = (await ListAsync(host, owner)).Types!;
        Assert.Equal("general", types[0].Id);
        Assert.Contains(types, type => type.Id == GmailTools.AgentType);
        Assert.DoesNotContain((await ListAsync(host, AgentApiHost.Carol)).Types!, type => type.Id == GmailTools.AgentType);
        using var created = await SendAsync(host, HttpMethod.Post, Route, owner,
            new SavePersonalAgentDraft("Mail", "Review insurance mail", null, AgentType: GmailTools.AgentType));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        var chat = $"/api/agents/personal/{draft.Id}";
        using var confirmed = await SendAsync(host, HttpMethod.Post, chat + "/confirmation", owner,
            new ConfirmPersonalAgent(draft.Revision, true));
        Assert.Equal(HttpStatusCode.NoContent, confirmed.StatusCode);

        var accounts = new List<GmailMailbox>();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var protect = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector(GmailMailboxConsent.RefreshPurpose);
            foreach (var actor in new[] { owner, owner, owner, owner, AgentApiHost.Alice })
            {
                var id = Guid.NewGuid();
                var mailbox = new GmailMailbox
                {
                    Id = id, OwnerAccountId = actor, MemberId = actor, HouseholdId = AgentApiHost.Household,
                    GoogleSubject = id.ToString("N"), Address = $"{id:N}@example.test",
                    ProtectedRefreshToken = protect.Protect(accounts.Count switch
                    {
                        1 => "fixture-partial",
                        2 => "fixture-reconnect",
                        3 => "fixture-provider-denied",
                        _ => id.ToString("N"),
                    }),
                    Revision = Guid.NewGuid(),
                };
                accounts.Add(mailbox);
                db.Add(mailbox);
            }
            await db.SaveChangesAsync();
        }

        using var submitted = await SendAsync(host, HttpMethod.Post, chat + "/chat", owner,
            new NewPersonalAgentMessage("Did Gema reply about insurance?", Guid.NewGuid(), draft.Revision));
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);
        var claim = await host.ClaimAsync();
        Assert.NotNull(claim);
        Assert.Equal(new[] { GmailTools.Read, GmailTools.Search }, claim.AllowedTools.Order());
        Assert.Equal("UTC", JsonSerializer.Deserialize<PersonalAgentInput>(claim.Item.Input)!.CivilTime!.TimeZone);
        var route = $"/api/agent/work/{claim.Item.Id}/gmail";
        async Task<HttpResponseMessage> Tool(string name, object input) => await host.Client.SendAsync(
            host.WithBearer(HttpMethod.Post, $"{route}/{name}", claim.WorkToken, input));

        using var all = await Tool("search", new GmailSearchRequest("from:gema@example.test insurance", null, null));
        all.EnsureSuccessStatusCode();
        var result = (await all.Content.ReadFromJsonAsync<GmailSearchResponse>())!;
        Assert.Equal(accounts.Take(4).Select(a => a.Id).Order(), result.Mailboxes.Select(m => m.ConnectionId).Order());
        var available = Assert.Single(result.Mailboxes, mailbox => mailbox.Coverage == "available");
        Assert.Equal(accounts[0].Id, available.ConnectionId);
        Assert.NotNull(Assert.Single(available.Threads).Url);
        var partial = Assert.Single(result.Mailboxes, mailbox => mailbox.Coverage == "partial");
        Assert.Equal(accounts[1].Id, partial.ConnectionId);
        Assert.Equal("continue", partial.NextPageToken);
        Assert.NotNull(Assert.Single(partial.Threads).Url);
        foreach (var account in accounts.Skip(2).Take(2))
        {
            var unavailable = Assert.Single(result.Mailboxes, mailbox => mailbox.ConnectionId == account.Id);
            Assert.Equal(account.Address, unavailable.Address);
            Assert.Equal("unavailable", unavailable.Coverage);
            Assert.Null(unavailable.NextPageToken);
            Assert.Empty(unavailable.Threads);
        }
        using var another = await Tool("thread", new GmailReadRequest(accounts[4].Id, "insurance"));
        Assert.Equal(HttpStatusCode.NotFound, another.StatusCode);
        using var read = await Tool("thread", new GmailReadRequest(accounts[0].Id, "insurance"));
        read.EnsureSuccessStatusCode();
        var evidence = (await read.Content.ReadFromJsonAsync<GmailThreadEvidence>())!;
        Assert.Equal("https://mail.google.com/mail/u/0/#all/insurance", evidence.Url);
        Assert.Equal("I reviewed the policy.", Assert.Single(evidence.Messages).Text);
        Assert.DoesNotContain("private attachment description", await read.Content.ReadAsStringAsync());

        using var removed = await SendAsync(host, HttpMethod.Delete, $"/api/personal/gmail/connections/{accounts[0].Id}", owner);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        using var disconnected = await Tool("thread", new GmailReadRequest(accounts[0].Id, "insurance"));
        Assert.Equal(HttpStatusCode.NotFound, disconnected.StatusCode);

        using var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new CompleteWorkRequest("Gema reviewed the policy.")));
        completed.EnsureSuccessStatusCode();

        var followUp = new NewPersonalAgentMessage("When did she reply?", Guid.NewGuid(), draft.Revision);
        using var denied = await SendAsync(host, HttpMethod.Post, chat + "/chat", AgentApiHost.Alice, followUp);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        using var accepted = await SendAsync(host, HttpMethod.Post, chat + "/chat", owner, followUp);
        Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        var next = await host.ClaimAsync();
        Assert.NotNull(next);
        Assert.Equal(claim.Item.Agent, next.Item.Agent);
        Assert.NotEqual(claim.Item.Id, next.Item.Id);
        Assert.Contains(GmailTools.Read, next.AllowedTools);

        using var followUpComplete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{next.Item.Id}/complete", next.WorkToken, new CompleteWorkRequest("The reply was today.")));
        followUpComplete.EnsureSuccessStatusCode();

        var sharedId = await host.PostRequestAsync(AgentApiHost.Alice, "Review the other member's Gmail.");
        var shared = await host.ClaimAsync();
        Assert.NotNull(shared);
        Assert.Equal(sharedId, shared.Item.Id);
        using var blocked = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{sharedId}/gmail/search", shared.WorkToken, new GmailSearchRequest("insurance", null, null)));
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.DoesNotContain(accounts[1].Address, await blocked.Content.ReadAsStringAsync());
    }

    private sealed class AgentMailWire : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.Host == "oauth2.googleapis.com")
            {
                var form = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
                var refreshToken = form["refresh_token"].ToString();
                return refreshToken == "fixture-reconnect"
                    ? new(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { error = "invalid_grant" }) }
                    : new(HttpStatusCode.OK) { Content = JsonContent.Create(new { access_token = refreshToken, token_type = "Bearer" }) };
            }

            var token = request.Headers.Authorization?.Parameter;
            if (token == "fixture-provider-denied")
                return new(HttpStatusCode.Unauthorized);
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            var operation = body.RootElement.GetProperty("params").GetProperty("name").GetString();
            var thread = new
            {
                id = "insurance", viewUrl = "https://mail.google.com/mail/u/0/#all/insurance", messageCount = 1,
                messages = new[] { new { id = "answer", sender = "gema@example.test", plaintextBody = "I reviewed the policy.",
                    attachments = new[] { new { filename = "private attachment description" } } } },
            };
            var result = operation switch
            {
                "search_threads" when token == "fixture-partial" => (object)new { threads = new[] { thread }, nextPageToken = "continue" },
                "search_threads" => new { threads = new[] { thread } },
                "get_thread" => thread,
                _ => throw new InvalidOperationException("Unexpected Gmail operation."),
            };
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(new { jsonrpc = "2.0", id = 1,
                result = new { structuredContent = result } }) };
        }
    }
}
