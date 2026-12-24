using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The agents host side (ADR-0022 decision 3): client credentials, a claim that returns a work token, and calls that are
/// checked against the item as stored. A web session, a missing token, a token of the wrong kind or an old generation
/// each get a refusal, and nothing a caller sends widens what the token names.
/// </summary>
public sealed class AgentApiEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Claim_without_credentials_is_401_and_a_web_session_cannot_reach_the_agent_routes()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = Guid.NewGuid();

        var none = await host.Client.PostAsJsonAsync("/api/agent/work/claim", new ClaimWorkRequest("host-test"));
        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent/work/claim", AgentApiHost.Alice, new ClaimWorkRequest("host-test")));
        var webOnWork = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", AgentApiHost.Alice));
        var webJwt = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, "/api/agent/work/claim", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJ4In0.c2ln"));

        none.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        web.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        webOnWork.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        webJwt.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_token_exchange_refuses_a_wrong_secret_and_a_wrong_client()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var secret = await host.Client.PostAsJsonAsync("/api/agent/token", new AgentTokenRequest(AgentApiHost.ClientId, "wrong"));
        var client = await host.Client.PostAsJsonAsync("/api/agent/token", new AgentTokenRequest("someone-else", AgentApiHost.ClientSecret));
        var ok = await host.Client.PostAsJsonAsync("/api/agent/token", new AgentTokenRequest(AgentApiHost.ClientId, AgentApiHost.ClientSecret));

        secret.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ok.Content.ReadFromJsonAsync<AgentTokenResponse>())!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task A_client_token_only_claims_and_a_work_token_only_serves_its_own_item()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var first = await host.PostRequestAsync(AgentApiHost.Alice, "First request");
        var second = await host.PostRequestAsync(AgentApiHost.Brian, "Second request");
        var clientToken = await host.ClientTokenAsync();
        var claimed = (await host.ClaimAsync(clientToken: clientToken))!;
        var other = claimed.Item.Id == first ? second : first;

        var clientOnHeartbeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claimed.Item.Id}/heartbeat", clientToken));
        var workOnClaim = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, "/api/agent/work/claim", claimed.WorkToken, new ClaimWorkRequest("host-test")));
        var workOnOtherItem = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{other}/heartbeat", claimed.WorkToken));
        var tampered = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claimed.Item.Id}/heartbeat", (claimed.WorkToken[0] == 'A' ? 'B' : 'A') + claimed.WorkToken[1..]));

        clientOnHeartbeat.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        workOnClaim.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        workOnOtherItem.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        tampered.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Claim_returns_the_item_with_its_text_a_work_token_and_no_household_fields()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Remind me about the dentist");

        var claimed = await host.ClaimAsync();

        claimed.Should().NotBeNull();
        claimed!.Item.Id.Should().Be(id);
        claimed.Item.Kind.Should().Be("agent-request");
        claimed.Item.Generation.Should().Be(1);
        claimed.Item.Attempt.Should().Be(1);
        claimed.WorkToken.Should().NotBeNullOrWhiteSpace();
        claimed.LeaseExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow);
        using var input = JsonDocument.Parse(claimed.Item.Input);
        input.RootElement.GetProperty("text").GetString().Should().Be("Remind me about the dentist");
        claimed.Item.Input.Should().NotContain(AgentApiHost.Alice.ToString(), "the host never learns which member asked");
        (await host.ClaimAsync()).Should().BeNull("one item is claimed by one holder");
    }

    [Fact]
    public async Task A_waiting_claim_returns_as_soon_as_a_request_is_queued()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var waiting = host.ClaimAsync(waitSeconds: 20);
        await Task.Delay(500);
        var started = DateTimeOffset.UtcNow;

        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Wake the host");
        var claimed = await waiting.WaitAsync(TimeSpan.FromSeconds(10));

        claimed!.Item.Id.Should().Be(id);
        (DateTimeOffset.UtcNow - started).Should().BeLessThan(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public async Task Heartbeat_then_complete_shows_the_answer_and_who_gave_it_to_the_owner_and_a_repeat_is_idempotent()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "What is for dinner?");
        var claimed = (await host.ClaimAsync())!;

        var heartbeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", claimed.WorkToken));
        var body = new CompleteWorkRequest("Pasta tonight.", new AnsweredBy("dev-stub", AnsweredByKinds.Stub));
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claimed.WorkToken, body));
        var repeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claimed.WorkToken, body));
        var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{id}", AgentApiHost.Alice));

        heartbeat.StatusCode.Should().Be(HttpStatusCode.OK);
        (await heartbeat.Content.ReadFromJsonAsync<HeartbeatResponse>())!.LeaseExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow);
        complete.StatusCode.Should().Be(HttpStatusCode.OK);
        repeat.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("status").GetString().Should().Be("completed");
        json.RootElement.GetProperty("answer").GetString().Should().Be("Pasta tonight.");
        json.RootElement.GetProperty("answeredBy").GetProperty("kind").GetString().Should().Be("stub");
        json.RootElement.GetProperty("answeredBy").GetProperty("endpoint").GetString().Should().Be("dev-stub");
    }

    [Fact]
    public async Task A_final_failure_shows_its_outcome_code_to_the_owner()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Anything");
        var claimed = (await host.ClaimAsync())!;

        var fail = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/fail", claimed.WorkToken,
            new FailWorkRequest(AgentOutcomeCodes.ModelUnavailable, Retryable: false)));
        var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{id}", AgentApiHost.Alice));

        fail.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("status").GetString().Should().Be("failed");
        json.RootElement.GetProperty("outcomeCode").GetString().Should().Be("model_unavailable");
        json.RootElement.GetProperty("answer").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_failure_code_outside_the_contract_is_a_400_and_changes_nothing()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Anything");
        var claimed = (await host.ClaimAsync())!;

        var fail = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/fail", claimed.WorkToken,
            new FailWorkRequest("something_else", Retryable: false)));

        fail.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var heartbeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", claimed.WorkToken));
        heartbeat.StatusCode.Should().Be(HttpStatusCode.OK, "the claim is still held");
    }

    [Fact]
    public async Task A_stale_generation_is_409_on_heartbeat_complete_and_fail()
    {
        await using var host = await AgentApiHost.StartAsync(database, settings: new() { ["Platform:Queue:LeaseDuration"] = "00:00:01" });
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Lease me");
        var first = (await host.ClaimAsync())!;

        var second = await host.ClaimAsync(waitSeconds: 15);

        second!.Item.Id.Should().Be(id);
        second.Item.Generation.Should().Be(2, "an expired lease returns the item with a higher generation");
        var heartbeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", first.WorkToken));
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", first.WorkToken,
            new CompleteWorkRequest("Too late", null)));
        var fail = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/fail", first.WorkToken,
            new FailWorkRequest(AgentOutcomeCodes.ModelUnavailable, Retryable: true)));

        heartbeat.StatusCode.Should().Be(HttpStatusCode.Conflict);
        complete.StatusCode.Should().Be(HttpStatusCode.Conflict);
        fail.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_work_token_expires_after_five_minutes()
    {
        await using var host = await AgentApiHost.StartAsync(database, fakeClock: true);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Be quick");
        var claimed = (await host.ClaimAsync())!;
        var fresh = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", claimed.WorkToken));

        host.Clock!.Advance(TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1));
        var expired = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", claimed.WorkToken));

        fresh.StatusCode.Should().Be(HttpStatusCode.OK);
        expired.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Request_text_and_answers_appear_in_no_captured_log()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var marker = $"marker-{Guid.NewGuid():N}";
        var answerMarker = $"answer-{Guid.NewGuid():N}";

        var id = await host.PostRequestAsync(AgentApiHost.Alice, $"Please remember {marker}");
        var claimed = (await host.ClaimAsync())!;
        await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claimed.WorkToken,
            new CompleteWorkRequest($"Noted {answerMarker}", new AnsweredBy("dev-stub", AnsweredByKinds.Stub))));
        await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{id}", AgentApiHost.Alice));
        await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Outsider, new { text = marker }));

        var logs = host.Logs.AllText();
        host.Logs.Entries.Should().NotBeEmpty("the capture must be live, or the assertions below are vacuous");
        logs.Should().Contain("AgentRequest", "the request chain logs the use cases by name");
        logs.Should().NotContain(marker);
        logs.Should().NotContain(answerMarker);
        logs.Should().NotContain(claimed.WorkToken);
    }
}
