using System.Net;
using System.Net.Http.Json;
using System.Text;
using DomusMind.Agents.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// An agent proposes a new version of a skill it uses through the agent route group (ADR-0022 decisions 3, 4 and 9). The core
/// checks the principal it derived, queues the proposal as work for the host and never lets the body activate anything.
/// </summary>
public sealed class SkillProposalEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task An_agent_proposes_a_version_of_its_own_skill_and_the_host_claims_it_as_skill_work()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var response = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var accepted = (await response.Content.ReadFromJsonAsync<ProposedSkillResponse>())!;
        accepted.Status.Should().Be(AgentRequestStatuses.Queued);
        var claimed = (await host.ClaimAsync())!;
        claimed.Item.Id.Should().Be(accepted.Id);
        claimed.Item.Kind.Should().Be(SkillWorkKinds.Proposal);
        claimed.Item.Agent.Should().Be("owl");
        claimed.AllowedTools.Should().BeEmpty("skill work has no tools");
        var input = SkillApi.InputOf(claimed);
        input.GetProperty("action").GetString().Should().Be(SkillActions.Propose);
        input.GetProperty("skill").GetString().Should().Be("owl");
        input.GetProperty("format").GetString().Should().Be(SkillFormatNames.Markdown);
        input.GetProperty("content").GetString().Should().Be(SkillApi.OwlText);
        input.GetProperty("summary").GetString().Should().Be("Shorter sentences");
        input.GetProperty("actorKind").GetString().Should().Be(SkillActorKinds.Agent);
        input.GetProperty("actorId").GetString().Should().Be("owl");
        input.GetProperty("autoActivation").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Only_a_platform_operator_can_submit_and_track_a_skill_proposal()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        const string path = "/api/platform/skills/owl/proposals";
        var body = new ProposeSkillVersionRequest("markdown", SkillApi.OwlText, "Shorter sentences");

        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Alice, body)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.ClaimAsync()).Should().BeNull();
        var proposal = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, path, AgentApiHost.Operator, body));
        proposal.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var receipt = (await proposal.Content.ReadFromJsonAsync<ProposedSkillResponse>())!;
        var status = proposal.Headers.Location!.ToString();

        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, status, AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, status, AgentApiHost.Operator));
        read.StatusCode.Should().Be(HttpStatusCode.OK);
        var tracked = (await read.Content.ReadFromJsonAsync<ProposedSkillResponse>())!;
        tracked.Should().Be(receipt);
        (await read.Content.ReadAsStringAsync()).Should().NotContain(SkillApi.OwlText.Trim());

        var claimed = (await host.ClaimAsync())!;
        claimed.Item.Kind.Should().Be(SkillWorkKinds.Proposal);
        claimed.AllowedTools.Should().BeEmpty();
        var input = SkillApi.InputOf(claimed);
        input.GetProperty("actorKind").GetString().Should().Be(SkillActorKinds.Operator);
        input.GetProperty("actorId").GetString().Should().Be(AgentApiHost.Operator.ToString());
        input.GetProperty("autoActivation").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Only_an_operator_can_ask_an_agent_for_a_skill_proposal_without_household_tools()
    {
        await using var host = await AgentApiHost.StartAsync(database, settings: new()
        {
            ["Platform:Operators:UserIds:1"] = AgentApiHost.Alice.ToString(),
        });
        var body = new { text = "Explain results in shorter sentences.", agent = "owl", skillImprovement = true };
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Brian, body)))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice, body)))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);

        var owl = (await host.ClaimAsync())!;
        owl.AllowedTools.Should().Equal(ToolNames.ProposeSkillVersion);
        SkillApi.InputOf(owl).GetProperty("text").GetString().Should().Be(body.text);
        var draft = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl"));
        draft.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var proposed = (await host.ClaimAsync())!;
        proposed.Item.Kind.Should().Be(SkillWorkKinds.Proposal);
        proposed.AllowedTools.Should().BeEmpty();
    }

    [Fact]
    public async Task Work_that_an_operator_did_not_ask_for_cannot_propose()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        await host.PostRequestAsync(AgentApiHost.Alice, "What is for dinner on Friday?");
        var family = (await host.ClaimAsync())!;
        family.AllowedTools.Should().NotContain(ToolNames.ProposeSkillVersion);

        var response = await host.Client.SendAsync(SkillApi.Propose(host, family, "owl"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.ClaimAsync()).Should().BeNull("nothing was queued");
    }

    [Theory]
    [InlineData("beaver")]
    [InlineData("Owl")]
    [InlineData("not-a-skill")]
    [InlineData("owl-2")]
    public async Task An_agent_cannot_propose_a_skill_it_does_not_use(string skill)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var response = await host.Client.SendAsync(SkillApi.Propose(host, owl, skill));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.ClaimAsync()).Should().BeNull("nothing was queued");
    }

    [Fact]
    public async Task Fields_that_try_to_activate_or_approve_are_ignored_and_the_proposal_stays_a_proposal()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);
        var request = host.WithBearer(HttpMethod.Post, $"/api/agent/work/{owl.Item.Id}/skills/owl/proposals", owl.WorkToken);
        request.Content = new StringContent(
            """
            {"format":"markdown","content":"# Owl\n\nAnswer briefly.\n","summary":"Plain wording",
             "activate":true,"state":"ACTIVE","approve":true,"autoActivation":true,"action":"approve",
             "actorKind":"operator","actorId":"someone","versionId":"11111111-1111-1111-1111-111111111111","digest":"abc"}
            """,
            Encoding.UTF8, "application/json");

        var response = await host.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var claimed = (await host.ClaimAsync())!;
        var input = SkillApi.InputOf(claimed);
        input.GetProperty("action").GetString().Should().Be(SkillActions.Propose);
        input.GetProperty("actorKind").GetString().Should().Be(SkillActorKinds.Agent);
        input.GetProperty("actorId").GetString().Should().Be("owl");
        input.GetProperty("autoActivation").GetBoolean().Should().BeFalse();
        input.TryGetProperty("versionId", out var version).Should().BeTrue();
        version.ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        claimed.Item.Input.Should().NotContain("ACTIVE").And.NotContain("activate").And.NotContain("someone");
    }

    [Theory]
    [InlineData("markdown", "", "Shorter sentences")]
    [InlineData("markdown", "   ", "Shorter sentences")]
    [InlineData("pdf", "# Owl", "Shorter sentences")]
    [InlineData("markdown", "# Owl", "")]
    public async Task A_proposal_with_missing_or_unknown_parts_is_refused_before_anything_is_queued(string format, string content, string summary)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var response = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl", new ProposeSkillVersionRequest(format, content, summary)));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task Oversize_content_and_summary_are_refused()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var content = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl", new ProposeSkillVersionRequest("markdown", new string('x', 16_385), "Long")));
        var summary = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl", new ProposeSkillVersionRequest("markdown", "# Owl", new string('s', 501))));

        content.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        summary.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task Without_a_work_token_with_a_client_token_or_with_a_web_session_the_proposal_is_unauthorized()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);
        var uri = $"/api/agent/work/{owl.Item.Id}/skills/owl/proposals";
        var body = new ProposeSkillVersionRequest("markdown", SkillApi.OwlText, "Shorter sentences");

        var anonymous = await host.Client.PostAsJsonAsync(uri, body);
        var client = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, uri, await host.ClientTokenAsync(), body));
        var web = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, uri, AgentApiHost.Alice, body));
        var operatorSession = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, uri, AgentApiHost.Operator, body));

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        client.StatusCode.Should().Be(HttpStatusCode.Forbidden, "a client token may only claim");
        web.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        operatorSession.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task The_claim_of_a_skill_work_item_cannot_itself_propose()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);

        var response = await host.Client.SendAsync(SkillApi.Propose(host, skillClaim, "owl"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task One_request_for_an_improvement_gives_one_proposal_whatever_the_agent_repeats()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var first = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl"));
        var again = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl"));
        var other = await host.Client.SendAsync(SkillApi.Propose(host, owl, "owl", new ProposeSkillVersionRequest("markdown", "# Owl\n\nAnswer briefly.\n", "Plain")));

        var firstId = (await first.Content.ReadFromJsonAsync<ProposedSkillResponse>())!.Id;
        (await again.Content.ReadFromJsonAsync<ProposedSkillResponse>())!.Id.Should().Be(firstId);
        (await other.Content.ReadFromJsonAsync<ProposedSkillResponse>())!.Id.Should().Be(firstId);
        (await host.ClaimAsync()).Should().NotBeNull();
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task The_proposal_route_is_documented_in_the_agent_group()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var unknownItem = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{Guid.NewGuid()}/skills/owl/proposals", owl.WorkToken, new ProposeSkillVersionRequest("markdown", "# Owl", "x")));

        unknownItem.StatusCode.Should().Be(HttpStatusCode.Forbidden, "a token for another item is refused by the group filter");
    }
}
