using System.Text.Json;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Tests.Telemetry;

public sealed class JsonLogTests
{
    private static (StringWriter Out, ILogger Logger) Create()
    {
        var output = new StringWriter();
        var provider = new JsonLineLoggerProvider(output, new FixedClock(Samples.Now), "node-a", "1.2.3");
        return (output, provider.CreateLogger("DomusMind.Node.Test"));
    }

    [Fact]
    public void Each_entry_is_one_json_object_on_one_line_with_the_common_fields()
    {
        var (output, logger) = Create();

        NodeLog.RequestCompleted(logger, "req-1", "uptime", "succeeded", "none");
        NodeLog.RequestRefused(logger, "req-2", "unknown", "not_listed");

        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lines.Should().HaveCount(2);
        using var doc = JsonDocument.Parse(lines[0]);
        var root = doc.RootElement;
        root.GetProperty("time").GetString().Should().Be("2026-12-24T10:30:00.0000000+00:00");
        root.GetProperty("level").GetString().Should().Be("Information");
        root.GetProperty("node").GetString().Should().Be("node-a");
        root.GetProperty("release").GetString().Should().Be("1.2.3");
        root.GetProperty("category").GetString().Should().Be("DomusMind.Node.Test");
        root.GetProperty("eventId").GetInt32().Should().Be(5301);
        root.GetProperty("requestId").GetString().Should().Be("req-1");
        root.GetProperty("outcome").GetString().Should().Be("succeeded");
        JsonDocument.Parse(lines[1]).RootElement.GetProperty("level").GetString().Should().Be("Warning");
    }

    [Fact]
    public void An_exception_is_written_as_its_type_name_never_its_message()
    {
        var (output, logger) = Create();

        logger.Log(LogLevel.Error, new EventId(5399, "Test"), "failure", new InvalidOperationException("SECRET-MESSAGE"), (s, e) => s);

        output.ToString().Should().Contain("InvalidOperationException").And.NotContain("SECRET-MESSAGE");
    }

    [Fact]
    public void Entries_below_the_information_level_are_dropped()
    {
        var (output, logger) = Create();

        logger.LogDebug("debug detail");

        output.ToString().Should().BeEmpty();
    }
}
