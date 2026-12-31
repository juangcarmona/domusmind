using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Telemetry;

/// <summary>QR-PLATFORM-TELEMETRY-PRIVACY: private marker text in a request, a policy or a failure reaches no log line and no metric.</summary>
public sealed class TelemetryPrivacyTests : IDisposable
{
    private const string Marker = "PRIVATE-MARKER-7f3a9c";

    private readonly string _dir = Directory.CreateTempSubdirectory("node-priv-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public async Task The_marker_text_appears_in_no_log_line_and_no_metric()
    {
        var unit = $"{Marker}.service";
        var logs = new StringWriter();
        var logger = new JsonLineLoggerProvider(logs, new FixedClock(Samples.Now), "node-a", "1.0.0").CreateLogger("test");
        var metrics = new NodeMetrics();
        var reporter = new ResultReporter("node-a", new FixedClock(Samples.Now), metrics, logger);
        var units = new FakeUnitControl { RestartThrows = new IOException($"cannot start {Marker}") };
        var probe = new FakeProbe();
        var executor = new RequestExecutor(new ReadingRunner(probe, units, reporter), new ActionRunner(units, new InMemoryStore(), reporter),
            new DomusMind.Node.Recipes.RecipeRunner(units, new InMemoryStore(), reporter, TimeProvider.System));
        var state = Samples.State(unit);
        metrics.SetPolicy(state.Info);

        var requests = new[]
        {
            Samples.Request("restart-service", new() { ["unit"] = unit }, "k1"),
            Samples.Request("restart-service", new() { ["unit"] = unit, ["note"] = Marker }, "k2"),
            Samples.Request("service-state", new() { ["unit"] = Marker + ".other" }, "k3"),
            Samples.Request("disk", new() { ["mount"] = "/" + Marker }, "k4"),
            Samples.Request(Marker, new() { ["unit"] = Marker }, "k5"),
            Samples.Request("service-state", new() { ["unit"] = unit }, "k6")
        };
        var results = new List<NodeResult>();
        foreach (var request in requests)
        {
            results.Add(await executor.ExecuteAsync(request, state, default));
        }
        metrics.WriteTextfile(_dir);

        logs.ToString().Should().NotBeEmpty().And.NotContain(Marker);
        metrics.Render().Should().NotContain(Marker);
        File.ReadAllText(Directory.GetFiles(_dir).Single()).Should().NotContain(Marker);
        results.Should().HaveCount(6);
        results.SelectMany(r => r.Values.Values.Append(r.ReasonCode ?? "")).Should().NotContain(v => v.Contains(Marker));
    }
}
