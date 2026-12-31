using DomusMind.Node.Protocol;
using DomusMind.Node.Reporting;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Reporting;

public sealed class ResultReporterTests
{
    private static readonly PolicyInfo Info = new("3", "abc");

    [Fact]
    public void The_result_names_the_request_the_source_and_the_node_clock_time()
    {
        var request = Samples.Request("load", key: "k9");

        var result = Samples.Reporter().Report(request, Info, NodeResultStatus.Succeeded, null, new() { ["load1"] = "0.2" }, "load");

        result.RequestId.Should().Be("req-k9");
        result.IdempotencyKey.Should().Be("k9");
        result.Source.Should().Be("node:node-a/load");
        result.ObservedAt.Should().Be(Samples.Now);
        result.Policy.Should().Be(Info);
        result.Values.Should().Contain("load1", "0.2");
    }

    [Fact]
    public async Task The_executor_sends_actions_to_the_action_runner_and_everything_else_to_the_reader_runner()
    {
        var units = new FakeUnitControl();
        var reporter = Samples.Reporter();
        var executor = new RequestExecutor(
            new DomusMind.Node.Readers.ReadingRunner(new FakeProbe(), units, reporter),
            new DomusMind.Node.Actions.ActionRunner(units, new InMemoryStore(), reporter),
            new DomusMind.Node.Recipes.RecipeRunner(units, new InMemoryStore(), reporter, TimeProvider.System));

        var read = await executor.ExecuteAsync(Samples.Request("uptime"), Samples.State(), default);
        var act = await executor.ExecuteAsync(Samples.Request("restart-service", new() { ["unit"] = Samples.Unit }), Samples.State(), default);
        var unknown = await executor.ExecuteAsync(Samples.Request("format-disk"), Samples.State(), default);

        read.Source.Should().Be("node:node-a/uptime");
        act.Source.Should().Be("node:node-a/restart-service");
        unknown.Status.Should().Be(NodeResultStatus.Refused);
        unknown.ReasonCode.Should().Be("unknown_capability");
        units.Restarted.Should().HaveCount(1);
    }
}
