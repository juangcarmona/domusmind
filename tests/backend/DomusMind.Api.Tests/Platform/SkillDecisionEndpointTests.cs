using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The operator, or a household manager when only the family is affected, decides a waiting skill version (BR-SKILL-ACTIVATION). The
/// decision goes through the core, which checks the role and the version the core recorded, and reaches the host as queued work.
/// </summary>
public sealed class SkillDecisionEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Theory]
    [InlineData("approve", SkillActions.Approve)]
    [InlineData("reject", SkillActions.Reject)]
    public async Task The_operator_decision_is_queued_as_skill_work_naming_the_exact_version_digest_and_actor(string decision, string action)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, digest) = await SkillApi.WaitingAsync(host, "Wide", "topic:documents");

        var response = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, digest, decision));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var queued = (await response.Content.ReadFromJsonAsync<ProposedSkillResponse>())!;
        var claimed = (await host.ClaimAsync())!;
        claimed.Item.Id.Should().Be(queued.Id);
        claimed.Item.Kind.Should().Be(SkillWorkKinds.Decision);
        claimed.Item.Agent.Should().Be("owl");
        var input = SkillApi.InputOf(claimed);
        input.GetProperty("action").GetString().Should().Be(action);
        input.GetProperty("skill").GetString().Should().Be("owl");
        input.GetProperty("versionId").GetGuid().Should().Be(version);
        input.GetProperty("digest").GetString().Should().Be(digest);
        input.GetProperty("actorKind").GetString().Should().Be(SkillActorKinds.Operator);
        input.GetProperty("actorId").GetString().Should().Be(AgentApiHost.Operator.ToString());
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("failed")]
    public async Task The_same_person_can_decide_again_when_the_first_decision_ended_without_effect(string ended)
    {
        await using var host = await AgentApiHost.StartAsync(database, fakeClock: true);
        var (version, digest) = await SkillApi.WaitingAsync(host, "Wide", "topic:documents");
        var first = await DecideAsync();
        (await DecideAsync()).Should().Be(first, "a repeated click has one effect");
        first.Status.Should().Be(AgentRequestStatuses.Queued);
        if (ended == "expired") host.Clock!.Advance(TimeSpan.FromMinutes(16));
        else
        {
            var claimed = (await host.ClaimAsync())!;
            (await DecideAsync()).Should().Be(first with { Status = AgentRequestStatuses.Claimed });
            (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{first.Id}/fail", claimed.WorkToken,
                new FailWorkRequest(AgentOutcomeCodes.ModelUnavailable, Retryable: false)))).EnsureSuccessStatusCode();
        }

        var again = await Task.WhenAll(DecideAsync(), DecideAsync());

        again[1].Should().Be(again[0]);
        again[0].Id.Should().NotBe(first.Id);
        again[0].Status.Should().Be(AgentRequestStatuses.Queued);
        var retried = (await host.ClaimAsync())!;
        retried.Item.Id.Should().Be(again[0].Id);
        SkillApi.InputOf(retried).GetProperty("versionId").GetGuid().Should().Be(version);
        (await host.ClaimAsync()).Should().BeNull();

        async Task<ProposedSkillResponse> DecideAsync()
        {
            var response = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, digest, "approve"));
            response.StatusCode.Should().Be(HttpStatusCode.Accepted);
            return (await response.Content.ReadFromJsonAsync<ProposedSkillResponse>())!;
        }
    }

    [Theory]
    [InlineData("Small")]
    [InlineData("Wide")]
    public async Task A_manager_may_decide_when_only_the_family_is_affected(string reach)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, digest) = reach == "Small"
            ? await SkillApi.WaitingAsync(host)
            : await SkillApi.WaitingAsync(host, "Wide", "topic:documents", "topic:read");

        var response = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Alice, version, digest, "approve"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var input = SkillApi.InputOf((await host.ClaimAsync())!);
        input.GetProperty("actorKind").GetString().Should().Be(SkillActorKinds.Manager);
        input.GetProperty("actorId").GetString().Should().Be(AgentApiHost.Alice.ToString());
    }

    [Theory]
    [InlineData("tool_change")]
    [InlineData("topic:grant")]
    [InlineData("topic:limit")]
    [InlineData("topic:cases")]
    [InlineData("topic:verifier")]
    [InlineData("topic:policy")]
    [InlineData("topic:share")]
    [InlineData("topic:send")]
    [InlineData("topic:tell")]
    [InlineData("topic:files")]
    [InlineData("topic:override")]
    [InlineData("topic:not wording")]
    public async Task A_manager_cannot_decide_a_change_that_reaches_beyond_the_family_and_nothing_changes(string reason)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, digest) = await SkillApi.WaitingAsync(host, "Wide", "topic:documents", reason);

        var response = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Alice, version, digest, "approve"));
        var operatorResponse = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, digest, "approve"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        operatorResponse.StatusCode.Should().Be(HttpStatusCode.Accepted, "the operator may always decide");
        (await host.ClaimAsync()).Should().NotBeNull("only the operator's decision was queued");
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task Someone_who_is_not_a_manager_changes_nothing()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, digest) = await SkillApi.WaitingAsync(host);

        var brian = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Brian, version, digest, "approve"));
        var outsider = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Outsider, version, digest, "reject"));
        var anonymous = await host.Client.PostAsJsonAsync($"/api/platform/skill-versions/{version}/decision", new { digest, decision = "approve" });

        brian.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.ClaimAsync()).Should().BeNull("no decision was queued");
    }

    [Fact]
    public async Task A_post_check_unavailable_notice_requires_the_live_product_check_and_its_exact_version()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, digest) = await SkillApi.WaitingAsync(host);
        var notice = new OperatorNoticeRequest(OperatorNoticeKinds.SkillPostCheckUnverified, version, digest,
            "Wide", [OperatorNoticeKinds.VerificationUnavailable]);
        (await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, digest, "approve"))).EnsureSuccessStatusCode();
        var approval = (await host.ClaimAsync())!;
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, approval, notice))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{approval.Item.Id}/complete", approval.WorkToken,
            new CompleteWorkRequest(SkillWorkOutcomes.Applied)))).EnsureSuccessStatusCode();

        var check = (await host.ClaimAsync())!;
        SkillApi.InputOf(check).GetProperty("action").GetString().Should().Be(SkillActions.Check);
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, check, notice with { VersionId = Guid.NewGuid() })))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, check, notice with { Digest = SkillApi.Hex('d') })))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, check, notice))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task An_unknown_version_is_404_for_the_operator_and_403_for_anyone_else_and_another_digest_is_409()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, digest) = await SkillApi.WaitingAsync(host);

        var unknownOperator = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, Guid.NewGuid(), digest, "approve"));
        var unknownBrian = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Brian, Guid.NewGuid(), digest, "approve"));
        var edited = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, SkillApi.Hex('d'), "approve"));
        var editedManager = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Alice, version, SkillApi.Hex('d'), "approve"));

        unknownOperator.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknownBrian.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        edited.StatusCode.Should().Be(HttpStatusCode.Conflict);
        editedManager.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await host.ClaimAsync()).Should().BeNull("a stale or edited version is never queued");
    }

    [Theory]
    [InlineData("activate", "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc")]
    [InlineData("", "cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc")]
    [InlineData("approve", "short")]
    [InlineData("approve", "")]
    public async Task A_decision_other_than_approve_or_reject_or_without_a_digest_is_refused(string decision, string digest)
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var (version, _) = await SkillApi.WaitingAsync(host);

        var response = await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, digest, decision));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task An_agent_principal_can_never_approve_or_activate()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        var version = Guid.NewGuid();
        var digest = SkillApi.Hex('c');
        (await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, version, digest, "Small", [])))).EnsureSuccessStatusCode();
        var uri = $"/api/platform/skill-versions/{version}/decision";

        var withWorkToken = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, uri, skillClaim.WorkToken, new { digest, decision = "approve" }));
        var withClientToken = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, uri, await host.ClientTokenAsync(), new { digest, decision = "approve" }));
        var onSwitch = await host.Client.SendAsync(host.WithBearer(HttpMethod.Put, "/api/platform/skill-activation", skillClaim.WorkToken, new { enabled = true }));

        withWorkToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        withClientToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        onSwitch.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.ClaimAsync()).Should().BeNull();
    }
}
