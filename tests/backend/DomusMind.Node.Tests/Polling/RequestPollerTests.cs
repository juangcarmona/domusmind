using System.Net;
using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Polling;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Node.Tests.Polling;

[Collection("node-core")]
public sealed class RequestPollerTests : IAsyncLifetime
{
    private readonly TestCa _ca = TestCa.Create("Test Operator CA");
    private System.Security.Cryptography.X509Certificates.X509Certificate2 _client = null!;
    private TestCore _core = null!;
    private NodeFiles _files = null!;

    public async Task InitializeAsync()
    {
        _client = _ca.IssueClient("node-a");
        _core = await TestCore.StartAsync(_ca, _ca.IssueServer());
        _core.BoundFingerprints.Add(_client.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
        _files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
    }

    public async Task DisposeAsync()
    {
        _files.Dispose();
        await _core.DisposeAsync();
        _ca.Dispose();
    }

    private sealed class RecordingHandler : IRequestHandler
    {
        public List<(NodeRequest Request, PolicyState Policy)> Seen { get; } = [];

        public Task<NodeResult> ExecuteAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken)
        {
            Seen.Add((request, policy));
            return Task.FromResult(new NodeResult(request.RequestId, request.IdempotencyKey, NodeResultStatus.Succeeded, null,
                new() { ["ok"] = "1" }, "node:node-a/fake", Samples.Now, policy.Info));
        }
    }

    private RequestPoller Poller(CoreClient core, IRequestHandler handler, NodeMetrics metrics, List<TimeSpan>? delays = null,
        Action? cancel = null, Action? publish = null, Func<PolicyState>? policy = null)
    {
        return new RequestPoller(core, policy ?? (() => Samples.State()), handler, metrics,
            new Backoff(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(60), () => 1.0), TimeSpan.FromSeconds(30),
            (delay, _) =>
            {
                delays?.Add(delay);
                cancel?.Invoke();
                return Task.CompletedTask;
            },
            () => 42.5, publish ?? (() => { }), NullLogger.Instance);
    }

    [Fact]
    public async Task One_cycle_claims_guards_runs_and_reports_each_request()
    {
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));
        _core.Pending.Enqueue(Samples.Request("load", key: "k2"));
        var handler = new RecordingHandler();
        var metrics = new NodeMetrics();
        var poller = Poller(new CoreClient(_files.CreateClient()), handler, metrics);

        var outcome = await poller.PollOnceAsync(CancellationToken.None);

        outcome.Should().Be(new PollOutcome(true, 2));
        handler.Seen.Select(s => s.Request.CapabilityId).Should().Equal("uptime", "load");
        _core.Reported.Select(r => r.IdempotencyKey).Order().Should().Equal("k1", "k2");
        _core.Reported.Should().OnlyContain(r => r.Status == NodeResultStatus.Succeeded && r.Source == "node:node-a/fake");
        metrics.Render().Should().Contain("domusmind_node_polls_total 1").And.Contain("domusmind_node_core_reachable 1");
    }

    [Fact]
    public async Task The_policy_is_loaded_for_every_cycle_and_reaches_the_handler()
    {
        var loads = 0;
        var handler = new RecordingHandler();
        var poller = Poller(new CoreClient(_files.CreateClient()), handler, new NodeMetrics(), policy: () =>
        {
            loads++;
            return Samples.State(unit: "unit-" + loads + ".service");
        });
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));
        await poller.PollOnceAsync(CancellationToken.None);
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k2"));
        await poller.PollOnceAsync(CancellationToken.None);

        loads.Should().Be(2);
        handler.Seen.Select(s => s.Policy.Policy!.Actions[0].Arguments!["unit"]).Should().Equal("unit-1.service", "unit-2.service");
    }

    [Fact]
    public async Task With_the_real_executor_a_listed_reading_succeeds_and_an_unlisted_one_is_refused()
    {
        var metrics = new NodeMetrics();
        var reporter = Samples.Reporter(metrics);
        var units = new FakeUnitControl();
        var executor = new RequestExecutor(new ReadingRunner(new FakeProbe(), units, reporter),
            new ActionRunner(units, new InMemoryStore(), reporter), new DomusMind.Node.Recipes.RecipeRunner(units, new InMemoryStore(), reporter, TimeProvider.System));
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));
        _core.Pending.Enqueue(Samples.Request("disk", new() { ["mount"] = "/etc" }, key: "k2"));
        var poller = Poller(new CoreClient(_files.CreateClient()), executor, metrics);

        await poller.PollOnceAsync(CancellationToken.None);

        var byKey = _core.Reported.ToDictionary(r => r.IdempotencyKey);
        byKey["k1"].Status.Should().Be(NodeResultStatus.Succeeded);
        byKey["k2"].Status.Should().Be(NodeResultStatus.Refused);
        units.Restarted.Should().BeEmpty();
    }

    [Fact]
    public async Task When_the_host_is_down_the_poller_backs_off_with_growing_delays_and_reports_unreachable()
    {
        var port = _core.Port;
        await _core.DisposeAsync();
        var delays = new List<TimeSpan>();
        using var stop = new CancellationTokenSource();
        var handler = new RecordingHandler();
        var metrics = new NodeMetrics();
        var published = 0;
        var poller = Poller(new CoreClient(_files.CreateClient()), handler, metrics, delays,
            cancel: () =>
            {
                if (delays.Count == 4)
                {
                    stop.Cancel();
                }
            },
            publish: () => published++);

        await poller.RunAsync(stop.Token);

        delays.Should().Equal(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(16));
        handler.Seen.Should().BeEmpty();
        metrics.Render().Should().Contain("domusmind_node_polls_total 4").And.Contain("domusmind_node_core_reachable 0");
        published.Should().BeGreaterThanOrEqualTo(4);
        port.Should().BeGreaterThan(0);
        _core = await TestCore.StartAsync(_ca, _ca.IssueServer());
    }

    [Fact]
    public async Task While_the_host_answers_the_delay_stays_at_the_interval_and_work_is_handled_once()
    {
        var delays = new List<TimeSpan>();
        using var stop = new CancellationTokenSource();
        var handler = new RecordingHandler();
        var poller = Poller(new CoreClient(_files.CreateClient()), handler, new NodeMetrics(), delays,
            cancel: () =>
            {
                if (delays.Count == 2)
                {
                    stop.Cancel();
                }
            });
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));

        await poller.RunAsync(stop.Token);

        delays.Should().OnlyContain(d => d == TimeSpan.FromSeconds(30));
        _core.ClaimCount.Should().Be(2);
        handler.Seen.Should().ContainSingle();
    }

    [Fact]
    public async Task The_node_opens_no_listening_socket()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var before = Listeners();
        before.Should().NotBeEmpty("the test core listens in this process, so the probe must see it");
        _core.Pending.Enqueue(Samples.Request("uptime", key: "k1"));
        var poller = Poller(new CoreClient(_files.CreateClient()), new RecordingHandler(), new NodeMetrics());

        await poller.PollOnceAsync(CancellationToken.None);

        Listeners().Should().BeEquivalentTo(before, "polling is outbound only (ADR-0019)");
    }

    [Fact]
    public void The_node_sources_contain_no_server_or_listener()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../src/backend/DomusMind.Node"));
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)).ToArray();
        files.Should().NotBeEmpty("the scan must find the node sources");
        string[] forbidden = ["TcpListener", "HttpListener", "Kestrel", "UseUrls", "WebApplication", "Microsoft.AspNetCore", "Socket.Listen", ".Listen("];

        var hits = files.SelectMany(f => forbidden.Where(token => File.ReadAllText(f).Contains(token, StringComparison.Ordinal)).Select(t => $"{Path.GetFileName(f)}: {t}"));

        hits.Should().BeEmpty();
    }

    /// <summary>Inodes of the sockets this process holds in the LISTEN state (Linux). Other processes on the machine do not count.</summary>
    private static string[] Listeners()
    {
        var owned = Directory.EnumerateFiles("/proc/self/fd").Select(f => new FileInfo(f).LinkTarget).Where(t => t?.StartsWith("socket:[", StringComparison.Ordinal) == true)
            .Select(t => t!["socket:[".Length..^1]).ToHashSet();
        return new[] { "/proc/net/tcp", "/proc/net/tcp6" }.SelectMany(File.ReadAllLines).Skip(0)
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(f => f.Length > 9 && f[3] == "0A" && owned.Contains(f[9])).Select(f => f[1] + "/" + f[9]).Order().ToArray();
    }
}
