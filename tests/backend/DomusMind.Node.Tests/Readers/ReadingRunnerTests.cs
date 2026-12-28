using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Readers;

public sealed class ReadingRunnerTests
{
    private readonly FakeProbe _probe = new();
    private readonly FakeUnitControl _units = new();

    private ReadingRunner Runner() => new(_probe, _units, Samples.Reporter());

    [Fact]
    public async Task A_listed_uptime_reading_succeeds_with_source_and_time()
    {
        var result = await Runner().ReadAsync(Samples.Request("uptime"), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Succeeded);
        result.Values["uptimeSeconds"].Should().Be("350735.47");
        result.Source.Should().Be("node:node-a/uptime");
        result.ObservedAt.Should().Be(Samples.Now);
    }

    [Fact]
    public async Task The_service_state_reading_reports_the_unit_state()
    {
        var result = await Runner().ReadAsync(Samples.Request("service-state", new() { ["unit"] = Samples.Unit }), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Succeeded);
        result.Values.Should().Contain("active", "active").And.Contain("sub", "running");
        _units.Queried.Should().Equal(Samples.Unit);
    }

    [Fact]
    public async Task The_disk_reading_reports_total_and_free_bytes_of_the_listed_mount()
    {
        var result = await Runner().ReadAsync(Samples.Request("disk", new() { ["mount"] = "/srv/data" }), Samples.State(), default);

        result.Values.Should().Contain("totalBytes", "1000000").And.Contain("freeBytes", "250000");
    }

    [Fact]
    public async Task An_unlisted_unit_is_refused_and_never_queried()
    {
        var result = await Runner().ReadAsync(Samples.Request("service-state", new() { ["unit"] = "other.service" }), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Refused);
        result.ReasonCode.Should().Be("argument_mismatch");
        _units.Queried.Should().BeEmpty();
    }

    [Fact]
    public async Task An_unreadable_source_gives_failed_not_made_up_values()
    {
        _probe.Memory = null;

        var result = await Runner().ReadAsync(Samples.Request("memory"), Samples.State(), default);

        result.Status.Should().Be(NodeResultStatus.Failed);
        result.ReasonCode.Should().Be("source_unreadable");
        result.Values.Should().BeEmpty();
    }

    [Fact]
    public async Task Without_a_usable_policy_every_reading_is_refused()
    {
        var unusable = new PolicyState(null, new PolicyInfo("unavailable", ""));

        var result = await Runner().ReadAsync(Samples.Request("uptime"), unusable, default);

        result.Status.Should().Be(NodeResultStatus.Refused);
        result.ReasonCode.Should().Be("policy_unavailable");
    }

    [Fact]
    public async Task The_result_carries_policy_version_and_hash_only()
    {
        var result = await Runner().ReadAsync(Samples.Request("load"), Samples.State(), default);

        result.Policy.Should().Be(new PolicyInfo("3", new string('a', 64)));
    }
}
