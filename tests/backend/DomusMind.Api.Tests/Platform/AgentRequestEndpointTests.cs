using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using DomusMind.Api.Controllers;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The household side of the round trip (ADR-0018, ADR-0022, ADR-0026): a signed-in member queues a request and reads
/// it back; nobody else can. Runs on the real queue in PostgreSQL through the real dispatcher chain.
/// </summary>
public sealed class AgentRequestEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task The_agent_catalogue_requires_a_household_session_and_lists_real_agents()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services => services.AddControllers().AddApplicationPart(typeof(FamilyAgentsController).Assembly),
            configureApp: app =>
            {
                app.MapControllers();
                return Task.CompletedTask;
            });
        const string path = "/api/agents";

        (await host.Client.GetAsync(path)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Outsider)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var agents = body.RootElement.EnumerateArray().ToArray();
        agents.Select(agent => agent.GetProperty("id").GetString()).Should().Equal("owl", "beaver", "elephant", "squirrel", "gecko");
        agents[0].GetProperty("delegates").EnumerateArray().Select(agent => agent.GetString()).Should().Contain("gecko");
        agents[0].GetProperty("delegates")[0].GetString().Should().Be("beaver");
        agents[1].GetProperty("tools")[0].GetString().Should().Be("search_knowledge");
    }

    [Fact]
    public async Task Only_a_linked_manager_can_name_the_existing_family_agent_without_changing_its_identity()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services => services.AddControllers().AddApplicationPart(typeof(FamilyAgentsController).Assembly),
            configureApp: app =>
            {
                app.MapControllers();
                return Task.CompletedTask;
            });
        const string url = "/api/agents/owl/name";
        var update = new { displayName = "Jeffrey" };

        using var member = await host.Client.SendAsync(host.AsMember(HttpMethod.Put, url, AgentApiHost.Brian, update));
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var otherHousehold = await host.Client.SendAsync(host.AsMember(HttpMethod.Put, url, AgentApiHost.Carol, update));
        otherHousehold.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var invalid = await host.Client.SendAsync(host.AsMember(HttpMethod.Put, url, AgentApiHost.Alice,
            new { displayName = new string('a', 81) }));
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var manager = await host.Client.SendAsync(host.AsMember(HttpMethod.Put, url, AgentApiHost.Alice, update));
        manager.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var listed = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agents", AgentApiHost.Brian));
        var entries = (await listed.Content.ReadFromJsonAsync<DomusMind.Modules.Platform.Contracts.FamilyAgentModel[]>())!;
        var coordinating = entries.Single(agent => agent.Id == "owl");
        coordinating.DisplayName.Should().Be("Jeffrey");
        coordinating.CanRename.Should().BeFalse();
        coordinating.Delegates.Should().Contain("beaver");

        using var reset = await host.Client.SendAsync(host.AsMember(HttpMethod.Put, url, AgentApiHost.Alice,
            new { displayName = " " }));
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var renamed = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agents", AgentApiHost.Alice));
        entries = (await renamed.Content.ReadFromJsonAsync<DomusMind.Modules.Platform.Contracts.FamilyAgentModel[]>())!;
        var original = entries.Single(agent => agent.Id == "owl");
        original.DisplayName.Should().BeNull();
        original.CanRename.Should().BeTrue();
    }

    [Fact]
    public async Task A_signed_in_member_gets_202_with_a_location_and_the_request_is_queued()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice, new { text = "Which bins go out on Thursday?" }));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var id = json.RootElement.GetProperty("id").GetGuid();
        json.RootElement.GetProperty("status").GetString().Should().Be("queued");
        response.Headers.Location!.ToString().Should().EndWith($"/api/agent-requests/{id}");
    }

    [Fact]
    public async Task A_member_can_route_a_request_to_a_catalogue_agent_only()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        const string path = "/api/agent-requests";
        var unknown = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Alice,
            new { text = "Find the warranty", agent = "unknown" }));
        unknown.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var accepted = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Alice,
            new { text = "Find the warranty", agent = "beaver" }));
        accepted.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var receipt = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, accepted.Headers.Location!.ToString(), AgentApiHost.Alice));
        using var body = JsonDocument.Parse(await receipt.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("agent").GetString().Should().Be("beaver");
        body.RootElement.GetProperty("documentsConsulted").GetBoolean().Should().BeFalse();
        var claim = await host.ClaimAsync();
        claim.Should().NotBeNull();
        claim!.Item.Agent.Should().Be("beaver");
    }

    [Fact]
    public async Task Posting_without_a_session_is_401_and_without_a_household_is_403()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var anonymous = await host.Client.PostAsJsonAsync("/api/agent-requests", new { text = "Hello" });
        var outsider = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Outsider, new { text = "Hello" }));

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_owner_reads_the_request_and_sees_it_queued()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan a quiet Sunday");

        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{id}", AgentApiHost.Alice));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("id").GetGuid().Should().Be(id);
        json.RootElement.GetProperty("status").GetString().Should().Be("queued");
        json.RootElement.GetProperty("outcomeCode").ValueKind.Should().Be(JsonValueKind.Null);
        json.RootElement.GetProperty("answer").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Another_member_and_an_unknown_id_both_get_404_and_an_anonymous_caller_gets_401()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan a quiet Sunday");

        var other = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{id}", AgentApiHost.Brian));
        var unknown = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/agent-requests/{Guid.NewGuid()}", AgentApiHost.Alice));
        var anonymous = await host.Client.GetAsync($"/api/agent-requests/{id}");

        other.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_request_text_is_refused_before_anything_is_queued(string text)
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice, new { text }));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.ClaimAsync()).Should().BeNull("a refused request must not reach the queue");
    }

    [Fact]
    public async Task A_repeat_with_the_same_idempotency_key_returns_the_first_request_and_queues_nothing_more()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var key = $"key-{Guid.NewGuid():N}";

        async Task<Guid> Post(Guid member, string? idempotencyKey)
        {
            var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", member, new { text = "Which bins go out on Thursday?" });
            if (idempotencyKey is not null) request.Headers.Add("Idempotency-Key", idempotencyKey);
            var response = await host.Client.SendAsync(request);
            response.StatusCode.Should().Be(HttpStatusCode.Accepted);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("id").GetGuid();
        }

        var first = await Post(AgentApiHost.Alice, key);
        var repeat = await Post(AgentApiHost.Alice, key);
        var otherMember = await Post(AgentApiHost.Brian, key);
        var withoutKeyA = await Post(AgentApiHost.Alice, null);
        var withoutKeyB = await Post(AgentApiHost.Alice, null);

        repeat.Should().Be(first);
        new[] { first, otherMember, withoutKeyA, withoutKeyB }.Distinct().Should().HaveCount(4, "a key is scoped to the member and no key means a new request");
    }

    [Fact]
    public async Task An_idempotency_key_longer_than_the_limit_is_a_400()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice, new { text = "Hello" });
        request.Headers.Add("Idempotency-Key", new string('k', 101));

        var response = await host.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
