using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// Only the platform operator rolls a skill back. The core checks the role and queues the rollback as skill work naming the exact
/// version and digest; the host checks it again. The notice the product writes when it rolls back is for the operator alone.
/// </summary>
public sealed class SkillRollbackEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static HttpRequestMessage Rollback(AgentApiHost host, Guid user, string skill, Guid versionId, string digest) =>
        host.AsMember(HttpMethod.Post, $"/api/platform/skills/{skill}/rollback", user, new { versionId, digest });

    [Fact]
    public async Task The_preview_claim_can_report_metadata_but_has_no_model_or_notice_authority()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        using var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post,
            "/api/platform/skills/owl/rollback-preview", AgentApiHost.Operator));
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var claim = (await host.ClaimAsync())!;
        SkillApi.InputOf(claim).GetProperty("action").GetString().Should().Be(SkillActions.PreviewRollback);
        claim.AllowedTools.Should().BeEmpty();
        claim.EvaluationTools.Should().BeNull();
        using var scope = host.Services.CreateScope();
        var calls = scope.ServiceProvider.GetRequiredService<IWorkModelCalls>();
        (await calls.TryChargeCallAsync(claim.Item.Id, claim.Item.Generation, CancellationToken.None)).Should().BeFalse();
        using var notice = await host.Client.SendAsync(SkillApi.WriteNotice(host, claim,
            new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, Guid.NewGuid(), SkillApi.Hex('a'), "Small", [])));
        notice.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_operator_rollback_is_queued_as_skill_work_naming_the_exact_version_digest_and_actor()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var version = Guid.NewGuid();
        var digest = SkillApi.Hex('a');

        var response = await host.Client.SendAsync(Rollback(host, AgentApiHost.Operator, "owl", version, digest));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var queued = (await response.Content.ReadFromJsonAsync<ProposedSkillResponse>())!;
        var claimed = (await host.ClaimAsync())!;
        claimed.Item.Id.Should().Be(queued.Id);
        claimed.Item.Kind.Should().Be(SkillWorkKinds.Decision);
        claimed.Item.Agent.Should().Be("owl");
        var input = SkillApi.InputOf(claimed);
        input.GetProperty("action").GetString().Should().Be(SkillActions.Rollback);
        input.GetProperty("skill").GetString().Should().Be("owl");
        input.GetProperty("versionId").GetGuid().Should().Be(version);
        input.GetProperty("digest").GetString().Should().Be(digest);
        input.GetProperty("actorKind").GetString().Should().Be(SkillActorKinds.Operator);
        input.GetProperty("actorId").GetString().Should().Be(AgentApiHost.Operator.ToString());
    }

    [Fact]
    public async Task Anyone_but_the_operator_is_refused_including_a_household_manager_and_nothing_is_queued()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var version = Guid.NewGuid();
        var digest = SkillApi.Hex('a');

        var manager = await host.Client.SendAsync(Rollback(host, AgentApiHost.Alice, "owl", version, digest));
        var member = await host.Client.SendAsync(Rollback(host, AgentApiHost.Brian, "owl", version, digest));
        var outsider = await host.Client.SendAsync(Rollback(host, AgentApiHost.Outsider, "owl", version, digest));
        var anonymous = await host.Client.PostAsJsonAsync($"/api/platform/skills/owl/rollback", new { versionId = version, digest });
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        var withWorkToken = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, "/api/platform/skills/owl/rollback", skillClaim.WorkToken, new { versionId = version, digest }));

        manager.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        withWorkToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.ClaimAsync()).Should().BeNull("no rollback was queued");
    }

    [Theory]
    [InlineData("short", false)]
    [InlineData("", false)]
    [InlineData("cccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccccc", true)]
    public async Task A_rollback_without_a_valid_digest_or_version_is_refused(string digest, bool emptyVersion)
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var response = await host.Client.SendAsync(Rollback(host, AgentApiHost.Operator, "owl", emptyVersion ? Guid.Empty : Guid.NewGuid(), digest));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task A_skill_name_that_is_not_a_skill_name_is_refused()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var response = await host.Client.SendAsync(Rollback(host, AgentApiHost.Operator, "Not%20A%20Skill", Guid.NewGuid(), SkillApi.Hex('a')));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.ClaimAsync()).Should().BeNull();
    }

    [Fact]
    public async Task A_rolled_back_notice_is_listed_for_the_operator_alone_whatever_reach_codes_it_carries()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var skillClaim = await SkillApi.ProposeAndClaimAsync(host);
        var version = Guid.NewGuid();

        var written = await host.Client.SendAsync(SkillApi.WriteNotice(host, skillClaim,
            new OperatorNoticeRequest(OperatorNoticeKinds.SkillRolledBack, version, SkillApi.Hex('a'), "Small", ["worse_case"])));

        written.StatusCode.Should().Be(HttpStatusCode.OK);
        var listed = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/platform/operator-notices", AgentApiHost.Operator));
        using var json = JsonDocument.Parse(await listed.Content.ReadAsStringAsync());
        var notice = json.RootElement.EnumerateArray().Should().ContainSingle().Subject;
        notice.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillRolledBack);
        notice.GetProperty("audience").GetString().Should().Be("operator");
        notice.GetProperty("reasons").EnumerateArray().Select(r => r.GetString()).Should().Equal("worse_case");
        // A rolled back notice is not a waiting notice: nobody can decide on it.
        (await host.Client.SendAsync(SkillApi.Decide(host, AgentApiHost.Operator, version, SkillApi.Hex('a'), "approve"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
