using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Actions;

public sealed class ActionRunnerTests
{
    private readonly FakeUnitControl _units = new();
    private readonly InMemoryStore _store = new();

    private ActionRunner Runner() => new(_units, _store, Samples.Reporter());

    private static NodeRequest Restart(string key = "key-1", string unit = Samples.Unit) =>
        Samples.Request("restart-service", new() { ["unit"] = unit }, key);

    [Fact]
    public async Task A_listed_restart_runs_once_and_reports_the_state_afterwards()
    {
        var result = await Runner().RunAsync(Restart(), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Succeeded);
        result.Values.Should().Contain("active", "active");
        result.Source.Should().Be("node:node-a/restart-service");
        _units.Restarted.Should().Equal(Samples.Unit);
        _store.Entries["key-1"].Result.Should().NotBeNull();
    }

    [Fact]
    public async Task A_repeated_key_returns_the_stored_result_and_does_not_run_again()
    {
        var first = await Runner().RunAsync(Restart(), Samples.State(), default);

        var second = await Runner().RunAsync(Restart(), Samples.State(), default);

        _units.Restarted.Should().HaveCount(1);
        second.Should().BeEquivalentTo(first);
    }

    [Fact]
    public async Task A_key_that_began_but_has_no_result_gives_unknown_and_is_not_retried()
    {
        _store.Begin("key-1");

        var result = await Runner().RunAsync(Restart(), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Unknown);
        result.ReasonCode.Should().Be("interrupted");
        _units.Restarted.Should().BeEmpty();
    }

    [Fact]
    public async Task An_unconfirmed_state_after_the_restart_gives_unknown_and_no_retry()
    {
        _units.State = null;

        var result = await Runner().RunAsync(Restart(), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Unknown);
        result.ReasonCode.Should().Be("state_unconfirmed");
        _units.Restarted.Should().HaveCount(1);
        (await Runner().RunAsync(Restart(), Samples.State(), default)).Status.Should().Be(NodeResultStatus.Unknown);
        _units.Restarted.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_restart_that_throws_gives_unknown_because_the_outcome_cannot_be_known()
    {
        _units.RestartThrows = new TimeoutException("took too long");

        var result = await Runner().RunAsync(Restart(), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Unknown);
        result.ReasonCode.Should().Be("outcome_unknown");
        _units.Restarted.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_failing_restart_command_is_reported_failed()
    {
        _units.RestartSucceeds = false;

        var result = await Runner().RunAsync(Restart(), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Failed);
        result.ReasonCode.Should().Be("restart_failed");
    }

    [Fact]
    public async Task A_unit_that_is_not_active_afterwards_is_reported_failed()
    {
        _units.State = new UnitState("loaded", "failed", "failed");

        var result = await Runner().RunAsync(Restart(), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Failed);
        result.ReasonCode.Should().Be("not_active_after_restart");
    }

    [Theory]
    [InlineData("other.service")]
    [InlineData("media-sync.service; reboot")]
    public async Task An_unit_outside_the_policy_is_refused_and_nothing_runs(string unit)
    {
        var result = await Runner().RunAsync(Restart(unit: unit), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Refused);
        _units.Restarted.Should().BeEmpty();
        _store.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task An_extra_argument_is_refused()
    {
        var request = Samples.Request("restart-service", new() { ["unit"] = Samples.Unit, ["force"] = "true" });

        var result = await Runner().RunAsync(request, Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Refused);
        result.ReasonCode.Should().Be("extra_argument");
        _units.Restarted.Should().BeEmpty();
    }

    [Fact]
    public async Task Without_a_usable_policy_nothing_runs()
    {
        var result = await Runner().RunAsync(Restart(), new PolicyState(null, new PolicyInfo("unavailable", "")), default);

        result.Status.Should().Be(NodeResultStatus.Refused);
        _units.Restarted.Should().BeEmpty();
    }

    [Fact]
    public void The_resolved_entry_is_the_policy_entry_whose_arguments_the_runner_uses()
    {
        var policy = Samples.Policy();

        var entry = PolicyResolver.Resolve(Restart(), policy);

        entry.Should().BeSameAs(policy.Actions.Single());
        PolicyResolver.Resolve(Restart(unit: "other.service"), policy).Should().BeNull();
    }
}
