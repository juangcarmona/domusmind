using DomusMind.Node.Hosting;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Hosting;

[Collection("node-core")]
public sealed class NodeHostTests : IAsyncLifetime
{
    private readonly TestCa _ca = TestCa.Create("Test Operator CA");
    private System.Security.Cryptography.X509Certificates.X509Certificate2 _client = null!;
    private TestCore _core = null!;

    public async Task InitializeAsync()
    {
        _client = _ca.IssueClient("node-a");
        _core = await TestCore.StartAsync(_ca, _ca.IssueServer());
        _core.BoundFingerprints.Add(_client.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
    }

    public async Task DisposeAsync()
    {
        await _core.DisposeAsync();
        _ca.Dispose();
    }

    [Fact]
    public async Task Enrol_sends_the_token_and_never_prints_it()
    {
        using var files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
        var output = new StringWriter();
        var error = new StringWriter();

        var code = await NodeHost.RunAsync(["enrol", files.ConfigPath, "marker-token-8841"], output, error, CancellationToken.None);

        code.Should().Be(0);
        _core.EnrolmentBodies.Should().ContainSingle().Which.Should().Contain("marker-token-8841");
        (output.ToString() + error).Should().NotContain("marker-token-8841");
        using var line = System.Text.Json.JsonDocument.Parse(output.ToString().Trim());
        line.RootElement.GetProperty("eventId").GetInt32().Should().Be(5306);
    }

    [Fact]
    public async Task Enrol_against_an_untrusted_core_fails_without_leaking_the_token()
    {
        using var other = TestCa.Create("Some Other CA");
        using var files = new NodeFiles(other.Certificate, _client, _core.BaseAddress);
        var output = new StringWriter();
        var error = new StringWriter();

        var code = await NodeHost.RunAsync(["enrol", files.ConfigPath, "marker-token-8841"], output, error, CancellationToken.None);

        code.Should().Be(1);
        _core.EnrolmentBodies.Should().BeEmpty();
        (output.ToString() + error).Should().NotContain("marker-token-8841");
    }

    [Fact]
    public async Task Run_polls_answers_a_listed_reading_and_writes_the_expiry_metric()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var output = new StringWriter();

        var run = NodeHost.RunAsync(["run", files.ConfigPath], output, new StringWriter(), stop.Token, TimeSpan.FromMilliseconds(100));
        while (_core.Reported.IsEmpty && !stop.IsCancellationRequested)
        {
            await Task.Delay(50);
        }

        stop.Cancel();
        var code = await run;

        code.Should().Be(0);
        var result = _core.Reported.Should().ContainSingle().Subject;
        result.Status.Should().Be(DomusMind.Node.Protocol.NodeResultStatus.Succeeded);
        result.Values.Should().ContainKey("uptimeSeconds");
        var metrics = await File.ReadAllTextAsync(Path.Combine(files.MetricsDirectory, NodeMetrics.TextfileName));
        metrics.Should().Contain("domusmind_node_certificate_expiry_days").And.Contain("domusmind_node_core_reachable 1");
        output.ToString().Should().Contain("\"eventId\"", "logs are JSON lines");
    }

    [Fact]
    public async Task An_unknown_command_or_missing_config_is_a_usage_error()
    {
        var error = new StringWriter();

        (await NodeHost.RunAsync(["serve"], new StringWriter(), error, CancellationToken.None)).Should().Be(2);
        (await NodeHost.RunAsync(["run", "/nonexistent/node.json"], new StringWriter(), error, CancellationToken.None)).Should().Be(1);
    }
}
