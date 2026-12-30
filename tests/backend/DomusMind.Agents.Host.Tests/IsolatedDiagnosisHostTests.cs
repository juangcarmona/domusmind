using System.Net;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;
using DomusMind.Agents.Host.Running;
using DomusMind.Agents.Host.Skills;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Tests;

public sealed class IsolatedDiagnosisHostTests
{
    private static ClaimWorkResponse Claim(params string[] tools) => new(
        new(Guid.NewGuid(), IsolatedNodeWork.Kind, OperatorNodeWork.Agent, "{}", 1, 1, 1, DateTimeOffset.UtcNow.AddSeconds(10)),
        "isolated-work-token", DateTimeOffset.UtcNow.AddSeconds(5), tools);

    private static AgentRunner Runner(FakeCore core, ServiceProvider services) => new(core.Client(Settings()), core,
        Options.Create(new CoreConnectionOptions { BaseUrl = "http://core.test", ClientId = "host", ClientSecret = "fixture" }),
        Options.Create(Settings()), new SkillStore(services.GetRequiredService<IServiceScopeFactory>(), TimeProvider.System));

    private static AgentsHostOptions Settings() => new()
    {
        SpecialistPollInterval = TimeSpan.FromMilliseconds(5), SpecialistWaitReserve = TimeSpan.FromMilliseconds(100)
    };

    [Fact]
    public async Task Explicit_isolated_work_invokes_one_typed_flow_without_loading_a_family_skill_or_calling_a_host_model()
    {
        var responses = new Queue<string>(["Queued", "Running", "Succeeded"]);
        var core = new FakeCore(call =>
        {
            call.Path.Should().Be("/api/agent/operation/isolated-diagnosis");
            return FakeCore.Json(HttpStatusCode.OK, "{\"status\":\"" + responses.Dequeue() + "\",\"executionId\":null}");
        });
        using var services = new ServiceCollection().BuildServiceProvider();
        var outcome = await Runner(core, services).RunAsync(Claim(IsolatedNodeWork.Tool), CancellationToken.None);

        outcome.Should().BeOfType<RunOutcome.Completed>().Which.Answer.Should().Be("Isolated diagnosis receipt available.");
        core.Calls.Should().HaveCount(3).And.OnlyContain(call => call.Method == HttpMethod.Post
            && call.Bearer == "isolated-work-token" && call.Body == "");
        core.Calls.SelectMany(call => call.Headers).Should().NotContain(header => header.StartsWith("X-", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Refused")]
    [InlineData("Failed")]
    [InlineData("Unknown")]
    [InlineData("Cancelled")]
    [InlineData("made-up-state")]
    public async Task A_non_successful_or_unknown_state_is_not_retried_or_turned_into_an_answer(string state)
    {
        var core = new FakeCore(_ => FakeCore.Json(HttpStatusCode.OK, "{\"status\":\"" + state + "\",\"executionId\":null}"));
        using var services = new ServiceCollection().BuildServiceProvider();
        var outcome = await Runner(core, services).RunAsync(Claim(IsolatedNodeWork.Tool), CancellationToken.None);
        outcome.Should().BeOfType<RunOutcome.Failed>().Which.Retryable.Should().BeFalse();
        core.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task A_lost_claim_stops_the_flow_without_reporting_a_completion()
    {
        var core = new FakeCore(_ => FakeCore.Json(HttpStatusCode.Conflict, "{}"));
        using var services = new ServiceCollection().BuildServiceProvider();
        (await Runner(core, services).RunAsync(Claim(IsolatedNodeWork.Tool), CancellationToken.None)).Should().BeOfType<RunOutcome.LeaseGone>();
        core.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task A_claim_without_the_one_exact_permission_never_calls_the_core()
    {
        var core = new FakeCore(_ => throw new InvalidOperationException("No request should occur."));
        using var services = new ServiceCollection().BuildServiceProvider();
        (await Runner(core, services).RunAsync(Claim(OperatorNodeWork.ReadTool), CancellationToken.None)).Should().BeOfType<RunOutcome.Failed>();
        (await Runner(core, services).RunAsync(Claim(IsolatedNodeWork.Tool, ToolNames.ReadHome), CancellationToken.None)).Should().BeOfType<RunOutcome.Failed>();
        core.Calls.Should().BeEmpty();
    }

    [Fact]
    public void Ordinary_family_work_cannot_build_the_isolated_tool()
    {
        var tools = new ToolFixture(new FakeCore(_ => FakeCore.Json(HttpStatusCode.OK, "{}")), "owl", [IsolatedNodeWork.Tool]);
        tools.Functions.Should().BeEmpty();
    }
    [Fact]
    public async Task Confirmed_repository_work_uses_one_typed_flow_without_loading_skills_or_a_host_model()
    {
        var responses = new Queue<string>(["Queued", "Running", "Succeeded"]);
        var core = new FakeCore(call =>
        {
            call.Path.Should().Be("/api/agent/operation/repository-preparation");
            return FakeCore.Json(HttpStatusCode.OK, "{\"status\":\"" + responses.Dequeue() + "\",\"executionId\":null}");
        });
        using var services = new ServiceCollection().BuildServiceProvider();
        var claim = Claim(RepositoryPreparationWork.Tool);
        claim = claim with { Item = claim.Item with { Kind = RepositoryPreparationWork.Kind } };
        var outcome = await Runner(core, services).RunAsync(claim, default);
        outcome.Should().BeOfType<RunOutcome.Completed>().Which.Answer.Should().Be("Repository preparation receipt available.");
        core.Calls.Should().HaveCount(3).And.OnlyContain(call => call.Method == HttpMethod.Post && call.Body == "");
    }

    [Theory]
    [InlineData("Refused")]
    [InlineData("Unknown")]
    [InlineData("Cancelled")]
    public async Task Repository_work_does_not_retry_or_publish_an_unconfirmed_result(string status)
    {
        var core = new FakeCore(_ => FakeCore.Json(HttpStatusCode.OK, "{\"status\":\"" + status + "\",\"executionId\":null}"));
        using var services = new ServiceCollection().BuildServiceProvider();
        var claim = Claim(RepositoryPreparationWork.Tool);
        claim = claim with { Item = claim.Item with { Kind = RepositoryPreparationWork.Kind } };
        (await Runner(core, services).RunAsync(claim, default)).Should().BeOfType<RunOutcome.Failed>().Which.Retryable.Should().BeFalse();
        core.Calls.Should().ContainSingle();
    }

    [Fact]
    public async Task Diagnosis_and_family_claims_cannot_gain_the_repository_preparation_tool()
    {
        var core = new FakeCore(_ => throw new InvalidOperationException("No core call expected."));
        using var services = new ServiceCollection().BuildServiceProvider();
        (await Runner(core, services).RunAsync(Claim(RepositoryPreparationWork.Tool), default)).Should().BeOfType<RunOutcome.Failed>();
        new ToolFixture(core, "owl", [RepositoryPreparationWork.Tool]).Functions.Should().BeEmpty();
        core.Calls.Should().BeEmpty();
    }

}
