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
