using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The host writes operator notices through an agent endpoint on its skill work; the operator lists them. A notice names the version
/// and the digest and carries no skill text. The core, not the host, decides who the change reaches.
/// </summary>
public sealed class OperatorNoticeEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static async Task<JsonElement[]> ListAsync(AgentApiHost host)
    {
        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/platform/operator-notices", AgentApiHost.Operator));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return [.. json.RootElement.EnumerateArray().Select(e => e.Clone())];
    }

    [Fact]
    public async Task A_waiting_notice_is_listed_for_the_operator_with_the_audience_the_core_decided()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        var family = Guid.NewGuid();
        var beyond = Guid.NewGuid();

        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, family, SkillApi.Hex('a'), "Wide", ["topic:documents"])))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, beyond, SkillApi.Hex('b'), "Wide", ["tool_change"])))).StatusCode.Should().Be(HttpStatusCode.OK);

        var notices = await ListAsync(host);
        notices.Should().HaveCount(2);
        var first = notices.Single(n => n.GetProperty("versionId").GetGuid() == family);
        first.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillWaiting);
        first.GetProperty("skill").GetString().Should().Be("owl");
        first.GetProperty("digest").GetString().Should().Be(SkillApi.Hex('a'));
        first.GetProperty("audience").GetString().Should().Be("family");
        first.GetProperty("reach").GetString().Should().Be("Wide");
        first.GetProperty("reasons").EnumerateArray().Select(r => r.GetString()).Should().Equal("topic:documents");
        first.GetProperty("at").GetDateTimeOffset().Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-5));
        notices.Single(n => n.GetProperty("versionId").GetGuid() == beyond).GetProperty("audience").GetString().Should().Be("operator");
    }

    [Fact]
    public async Task An_automatic_activation_is_recorded_for_the_operator()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        var version = Guid.NewGuid();

        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillAutoActivated, version, SkillApi.Hex('a'), "Small", [])))).StatusCode.Should().Be(HttpStatusCode.OK);

        var notice = (await ListAsync(host)).Should().ContainSingle().Subject;
        notice.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillAutoActivated);
        notice.GetProperty("reach").GetString().Should().Be("Small");
    }

    [Fact]
    public async Task The_same_notice_written_twice_is_listed_once()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        var notice = new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, Guid.NewGuid(), SkillApi.Hex('a'), "Small", []);

        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, notice))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, notice))).StatusCode.Should().Be(HttpStatusCode.OK);

        (await ListAsync(host)).Should().HaveCount(1);
    }

    [Fact]
    public async Task Only_skill_work_may_write_a_notice_not_an_agent_answering_a_request()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var owl = await SkillApi.ClaimOwlAsync(host);

        var response = await host.Client.SendAsync(SkillApi.WriteNotice(host, owl,
            new OperatorNoticeRequest(OperatorNoticeKinds.SkillAutoActivated, Guid.NewGuid(), SkillApi.Hex('a'), "Small", [])));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ListAsync(host)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("skill_deleted", "Small", 64)]
    [InlineData("skill_waiting", "Medium", 64)]
    [InlineData("skill_waiting", "Small", 10)]
    [InlineData("skill_waiting", "Small", 65)]
    public async Task A_notice_with_an_unknown_kind_reach_or_malformed_digest_is_refused(string kind, string reach, int digestLength)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);

        var response = await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim,
            new OperatorNoticeRequest(kind, Guid.NewGuid(), new string('a', digestLength), reach, [])));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ListAsync(host)).Should().BeEmpty();
    }

    [Fact]
    public async Task Only_the_operator_lists_notices()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, Guid.NewGuid(), SkillApi.Hex('a'), "Small", [])))).EnsureSuccessStatusCode();

        var manager = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/platform/operator-notices", AgentApiHost.Alice));
        var member = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/platform/operator-notices", AgentApiHost.Brian));
        var anonymous = await host.Client.GetAsync("/api/platform/operator-notices");
        var agent = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, "/api/platform/operator-notices", skillClaim.WorkToken));

        manager.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        agent.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_notice_never_carries_skill_text()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host, "# Owl\n\nSECRET-SKILL-WORDING answer briefly.\n");
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, Guid.NewGuid(), SkillApi.Hex('a'), "Small", [])))).EnsureSuccessStatusCode();

        var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/platform/operator-notices", AgentApiHost.Operator));

        (await response.Content.ReadAsStringAsync()).Should().NotContain("SECRET-SKILL-WORDING");
    }
}
