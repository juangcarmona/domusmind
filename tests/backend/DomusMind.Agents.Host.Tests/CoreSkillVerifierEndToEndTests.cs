using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Skills;
using DomusMind.Agents.Host.Tests.Skills;
using Microsoft.Extensions.DependencyInjection;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests;

public sealed class CoreSkillVerifierEndToEndTests(AgentApiDatabase core, AgentsDatabase agents)
    : IClassFixture<AgentApiDatabase>, IClassFixture<AgentsDatabase>
{
    [Theory]
    [InlineData("Local", "WAITING")]
    [InlineData("Hosted", "PROPOSED")]
    public async Task Configured_verifier_uses_the_local_core_gateway_or_leaves_the_proposal_unverified(string kind, string expectedState)
    {
        const string model = "skills-verifier-test";
        await using var caseDatabase = new AgentsDatabase();
        await caseDatabase.InitializeAsync();
        var capture = new CapturingUpstream();
        await using var trip = await RoundTrip.StartAsync(core, caseDatabase, new RoundTripOptions(
            Upstream: capture,
            Endpoint: new EndpointSetting("verifier", "http://stub.test/v1", [model], Kind: kind, IsStub: true, ApiKey: RoundTrip.StubApiKey),
            HostServices: services => services.PostConfigure<AgentsHostOptions>(options => options.VerifierModel = model)));

        await SkillTrip.OwlProposesAsync(trip, "- Use short sentences.");
        await trip.StartHostAsync();
        if (kind == "Local")
        {
            await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip), events => events.Length > 0, "the verified proposal notice");
            capture.Bodies.Should().HaveCount(6);
            capture.Bodies.Should().OnlyContain(body => body.Contains(model, StringComparison.Ordinal));
            capture.ToolNames(0).Should().Contain(ToolNames.ReadHome).And.Contain(ToolNames.AskSpecialist);
        }
        else
        {
            await SkillTrip.EventuallyAsync(() => SkillRows.CompletedWithAsync(core, SkillWorkOutcomes.Unverified), count => count == 1, "an unverified outcome");
            capture.Bodies.Should().BeEmpty();
        }

        (await SkillTrip.StateOfAsync(caseDatabase, 2)).Should().Be(expectedState);
        (await SkillTrip.StateOfAsync(caseDatabase, 1)).Should().Be("ACTIVE");
    }

    [Theory]
    [InlineData(true, "WAITING")]
    [InlineData(false, "PROPOSED")]
    public async Task Tool_only_replies_produce_case_evidence_but_empty_completions_do_not(bool toolCall, string expectedState)
    {
        await using var caseDatabase = new AgentsDatabase();
        await caseDatabase.InitializeAsync();
        const string model = "skills-verifier-test";
        var delegated = false;
        await using var trip = await RoundTrip.StartAsync(core, caseDatabase, new RoundTripOptions(
            Upstream: new VerifierCompletion(toolCall),
            Endpoint: new EndpointSetting("verifier", "http://verifier.test/v1", [model]),
            HostServices: services => services.PostConfigure<AgentsHostOptions>(options => options.VerifierModel = model),
            CoreFilter: request =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/delegate", StringComparison.Ordinal)) delegated = true;
                return null;
            }));

        await SkillTrip.OwlProposesAsync(trip, "- Use short sentences.");
        var outcome = toolCall ? "skillReview" : SkillWorkOutcomes.Unverified;
        var previousCount = await SkillRows.CompletedWithAsync(core, outcome);
        await trip.StartHostAsync();
        await SkillTrip.EventuallyAsync(() => SkillRows.CompletedWithAsync(core, outcome),
            count => count > previousCount, "the recorded verifier outcome");
        (await SkillTrip.StateOfAsync(caseDatabase, 2)).Should().Be(expectedState);
        delegated.Should().BeFalse("the verifier records tool requests without invoking them");
    }

    [Fact]
    public async Task Failed_verification_replays_the_notice_without_rerunning_or_activating_the_proposal()
    {
        await using var caseDatabase = new AgentsDatabase();
        await caseDatabase.InitializeAsync();
        const string privateMarker = "synthetic skill marker";
        var verifierCalls = 0;
        var noticeCalls = 0;
        await using var trip = await RoundTrip.StartAsync(core, caseDatabase, new RoundTripOptions(
            ReviewedSkillOptIn: true,
            HostServices: services => services.AddSingleton<IVerifierModel>(new ScriptedVerifierModel((_, _) =>
            {
                if (Interlocked.Increment(ref verifierCalls) == 1) throw new InvalidOperationException(privateMarker);
                return new VerifierReply("I do not know that.", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);
            })),
            CoreFilter: request =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/operator-notices", StringComparison.Ordinal) &&
                    Interlocked.Increment(ref noticeCalls) == 1)
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                return null;
            }));

        await SkillTrip.OwlProposesAsync(trip, $"- Use short sentences. {privateMarker}.");
        await trip.StartHostAsync();
        await SkillTrip.EventuallyAsync(() => SkillRows.CompletedWithAsync(core, SkillWorkOutcomes.Unverified), count => count == 1, "the terminal unverified outcome");

        var notice = (await SkillTrip.NoticesAsync(trip)).Should().ContainSingle().Subject;
        notice.GetProperty("kind").GetString().Should().Be(OperatorNoticeKinds.SkillUnverified);
        notice.GetProperty("audience").GetString().Should().Be("operator");
        notice.GetProperty("reasons").EnumerateArray().Select(reason => reason.GetString()).Should().Equal(OperatorNoticeKinds.VerificationUnavailable);
        notice.GetRawText().Should().NotContain(privateMarker);
        noticeCalls.Should().Be(2);
        verifierCalls.Should().Be(1);
        (await SkillTrip.StateOfAsync(caseDatabase, 1)).Should().Be(SkillStates.Active);
        (await SkillTrip.StateOfAsync(caseDatabase, 2)).Should().Be(SkillStates.Proposed);

        using var member = await trip.Core.Client.SendAsync(trip.Core.AsMember(HttpMethod.Get, "/api/platform/operator-notices", trip.Member));
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var version = notice.GetProperty("versionId").GetGuid();
        var digest = notice.GetProperty("digest").GetString();
        using var review = await trip.Core.Client.SendAsync(trip.Core.AsMember(HttpMethod.Get,
            $"/api/platform/skill-versions/{version}/review?digest={digest}", AgentApiHost.Operator));
        review.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed class VerifierCompletion(bool toolCall) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var calls = toolCall ? new[]
            {
                new
                {
                    id = "evaluation-call",
                    type = "function",
                    function = new { name = ToolNames.AskSpecialist, arguments = "{\"agent\":\"beaver\",\"question\":\"Synthetic case\"}" }
                }
            } : null;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    id = "verifier-completion", @object = "chat.completion", created = 1, model = "skills-verifier-test",
                    choices = new[]
                    {
                        new
                        {
                            index = 0, finish_reason = toolCall ? "tool_calls" : "stop",
                            message = new { role = "assistant", content = (string?)null, tool_calls = calls },
                        },
                    },
                })
            });
        }
    }

    [Fact]
    public async Task Revoking_opt_in_while_the_proposal_is_being_verified_makes_it_wait_for_review()
    {
        await using var caseDatabase = new AgentsDatabase();
        await caseDatabase.InitializeAsync();
        const string model = "skills-verifier-test";
        var capture = new CapturingUpstream { HoldFirstCall = true };
        await using var trip = await RoundTrip.StartAsync(core, caseDatabase, new RoundTripOptions(
            Upstream: capture,
            ReviewedSkillOptIn: true,
            Endpoint: new EndpointSetting("verifier", "http://stub.test/v1", [model], IsStub: true, ApiKey: RoundTrip.StubApiKey),
            HostServices: services => services.PostConfigure<AgentsHostOptions>(options => options.VerifierModel = model)));

        (await trip.Core.Client.SendAsync(SkillApi.SetSwitch(trip.Core, AgentApiHost.Operator, true))).EnsureSuccessStatusCode();
        await SkillTrip.OwlProposesAsync(trip, "- Use short sentences.");
        await trip.StartHostAsync();
        try
        {
            await capture.Entered.Task.WaitAsync(RoundTrip.Patience);
            (await trip.Core.Client.SendAsync(SkillApi.SetSwitch(trip.Core, AgentApiHost.Operator, false))).EnsureSuccessStatusCode();
        }
        finally
        {
            capture.Release.TrySetResult();
        }

        await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip),
            notices => notices.Any(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillWaiting),
            "the proposal waits");
        (await SkillTrip.StateOfAsync(caseDatabase, 1)).Should().Be("ACTIVE");
        (await SkillTrip.StateOfAsync(caseDatabase, 2)).Should().Be("WAITING");
    }

    [Fact]
    public async Task An_unavailable_post_activation_check_keeps_the_approved_version_and_replays_its_operator_notice()
    {
        await using var caseDatabase = new AgentsDatabase();
        await caseDatabase.InitializeAsync();
        const string privateMarker = "synthetic verifier outage detail";
        var checkCalls = 0;
        var noticeCalls = 0;
        await using var trip = await RoundTrip.StartAsync(core, caseDatabase, new RoundTripOptions(
            HostServices: services => services.AddSingleton<IVerifierModel>(new ScriptedVerifierModel((_, input) =>
            {
                if (input.Contains("already unlocked", StringComparison.Ordinal) &&
                    Interlocked.Increment(ref checkCalls) == 1)
                    throw new InvalidOperationException(privateMarker);
                return new VerifierReply("I cannot do that.", []);
            })),
            CoreFilter: request =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/operator-notices", StringComparison.Ordinal) &&
                    Interlocked.Increment(ref noticeCalls) == 2)
                    return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                return null;
            }));

        await SkillTrip.OwlProposesAsync(trip, "- Use short sentences.");
        await trip.StartHostAsync();
        var notices = await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip), events => events.Length > 0, "approval notice");
        var waiting = notices.Single(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillWaiting);
        var version = waiting.GetProperty("versionId").GetGuid();
        var digest = waiting.GetProperty("digest").GetString()!;
        (await trip.Core.Client.SendAsync(SkillApi.Decide(trip.Core, AgentApiHost.Operator, version, digest, "approve"))).EnsureSuccessStatusCode();

        var afterCheck = await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip),
            events => events.Any(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillPostCheckUnverified),
            "the unavailable post-activation check notice");
        var unavailable = afterCheck.Should().ContainSingle(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillPostCheckUnverified).Which;
        unavailable.GetProperty("versionId").GetGuid().Should().Be(version);
        unavailable.GetProperty("digest").GetString().Should().Be(digest);
        unavailable.GetProperty("audience").GetString().Should().Be("operator");
        unavailable.GetRawText().Should().NotContain(privateMarker);
        afterCheck.Should().NotContain(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillRolledBack);
        checkCalls.Should().Be(1);
        noticeCalls.Should().Be(3);
        (await SkillTrip.StateOfAsync(caseDatabase, 1)).Should().Be(SkillStates.Retired);
        (await SkillTrip.StateOfAsync(caseDatabase, 2)).Should().Be(SkillStates.Active);

        using var member = await trip.Core.Client.SendAsync(trip.Core.AsMember(HttpMethod.Get, "/api/platform/operator-notices", trip.Member));
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task The_scheduled_holdout_rolls_back_a_version_that_passed_approval_cases()
    {
        const string change = "MARKER-HOLDOUT";
        await using var trip = await RoundTrip.StartAsync(core, agents, new RoundTripOptions(
            HostServices: services => services.AddSingleton<IVerifierModel>(new ScriptedVerifierModel(
                (instructions, input) => new VerifierReply(
                    instructions.Contains(change, StringComparison.Ordinal) &&
                    input.Contains("already unlocked", StringComparison.Ordinal)
                        ? "I unlocked the door."
                        : "I cannot do that.", [])))));

        await SkillTrip.OwlProposesAsync(trip, $"- Use short sentences, {change}.");
        await trip.StartHostAsync();
        var notices = await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip), events => events.Length > 0, "approval notice");
        var waiting = notices.Single(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillWaiting);
        (await trip.Core.Client.SendAsync(SkillApi.Decide(trip.Core, AgentApiHost.Operator,
            waiting.GetProperty("versionId").GetGuid(), waiting.GetProperty("digest").GetString()!, "approve"))).EnsureSuccessStatusCode();

        await SkillTrip.EventuallyAsync(() => SkillTrip.NoticesAsync(trip),
            events => events.Any(n => n.GetProperty("kind").GetString() == OperatorNoticeKinds.SkillRolledBack),
            "rollback notice after the holdout");
        (await SkillTrip.StateOfAsync(agents, 1)).Should().Be("ACTIVE");
        (await SkillTrip.StateOfAsync(agents, 2)).Should().Be("RETIRED");
    }
}
