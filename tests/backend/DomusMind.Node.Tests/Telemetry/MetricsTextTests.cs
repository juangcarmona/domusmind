using DomusMind.Node.Protocol;
using DomusMind.Node.Telemetry;

namespace DomusMind.Node.Tests.Telemetry;

public sealed class MetricsTextTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("node-prom-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static NodeMetrics Sample()
    {
        var m = new NodeMetrics();
        m.IncrementPolls();
        m.IncrementPolls();
        m.RecordRequest(NodeResultStatus.Succeeded);
        m.RecordRequest(NodeResultStatus.Refused);
        m.RecordRefusal("not_listed");
        m.SetCoreReachable(true);
        m.SetCertificateExpiryDays(41.5);
        m.SetPolicy(new PolicyInfo("3", "abc123"));
        return m;
    }

    [Fact]
    public void The_text_has_help_type_and_sample_lines_in_the_prometheus_format()
    {
        var text = Sample().Render();

        text.Should().Contain("# HELP domusmind_node_polls_total ").And.Contain("# TYPE domusmind_node_polls_total counter");
        text.Should().Contain("domusmind_node_polls_total 2\n");
        text.Should().Contain("domusmind_node_requests_total{outcome=\"succeeded\"} 1\n");
        text.Should().Contain("domusmind_node_requests_total{outcome=\"refused\"} 1\n");
        text.Should().Contain("domusmind_node_requests_total{outcome=\"unknown\"} 0\n");
        text.Should().Contain("domusmind_node_refusals_total{reason=\"not_listed\"} 1\n");
        text.Should().Contain("# TYPE domusmind_node_core_reachable gauge").And.Contain("domusmind_node_core_reachable 1\n");
        text.Should().Contain("domusmind_node_certificate_expiry_days 41.5\n");
        text.Should().Contain("domusmind_node_policy_info{version=\"3\",hash=\"abc123\"} 1\n");
        text.Should().EndWith("\n");
    }

    [Fact]
    public void Every_line_is_a_comment_or_a_valid_sample()
    {
        var sample = new System.Text.RegularExpressions.Regex(@"^[a-z_]+(\{[a-z_]+=""[^""\n]*""(,[a-z_]+=""[^""\n]*"")*\})? -?[0-9]+(\.[0-9]+)?$");

        foreach (var line in Sample().Render().Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            (line.StartsWith("# HELP ") || line.StartsWith("# TYPE ") || sample.IsMatch(line)).Should().BeTrue($"'{line}' must be valid");
        }
    }

    [Fact]
    public void A_label_value_is_escaped()
    {
        var m = new NodeMetrics();
        m.SetPolicy(new PolicyInfo("a\"b\\c\nd", "h"));

        m.Render().Should().Contain("version=\"a\\\"b\\\\c\\nd\"");
    }

    [Fact]
    public void The_textfile_is_written_atomically_to_the_directory_with_no_temp_file_left()
    {
        Sample().WriteTextfile(_dir);

        var files = Directory.GetFiles(_dir);
        files.Should().ContainSingle().Which.Should().EndWith(".prom");
        File.ReadAllText(files[0]).Should().Be(Sample().Render());
    }

    [Fact]
    public void The_textfile_and_its_directory_are_group_readable_for_a_collector_in_the_node_group()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var directory = Path.Combine(_dir, "metrics");
        Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Sample().WriteTextfile(directory);

        File.GetUnixFileMode(Path.Combine(directory, NodeMetrics.TextfileName)).Should().Be(NodeMetrics.FileMode);
        File.GetUnixFileMode(directory).HasFlag(UnixFileMode.GroupRead | UnixFileMode.GroupExecute).Should().BeTrue();
        File.GetUnixFileMode(directory).Should().NotHaveFlag(UnixFileMode.OtherRead);
    }

    [Fact]
    public void Every_metric_uses_the_domusmind_node_prefix_so_it_cannot_collide_with_node_exporter()
    {
        Sample().Render().Split('\n').Where(l => l.Length > 0 && !l.StartsWith('#')).Should().OnlyContain(l => l.StartsWith("domusmind_node_"));
    }

    [Fact]
    public void Writing_again_replaces_the_file()
    {
        var m = Sample();
        m.WriteTextfile(_dir);
        m.IncrementPolls();
        m.WriteTextfile(_dir);

        File.ReadAllText(Directory.GetFiles(_dir).Single()).Should().Contain("domusmind_node_polls_total 3\n");
    }
}
