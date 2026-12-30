using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Polling;
using DomusMind.Node.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Real node polling/journals; the helper only witnesses stop and Core has no acknowledgement of these uncertain histories.</summary>
[SupportedOSPlatform("linux")]
internal sealed class NodeRetentionFixture : HttpMessageHandler, IAsyncDisposable
{
    private readonly string root = Path.Combine("/tmp", "dm699-retention-" + Guid.NewGuid().ToString("N"));
    private readonly string profile;
    private readonly Func<string, Task> report;
    private readonly Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private readonly CancellationTokenSource stop = new(TimeSpan.FromSeconds(30));
    private readonly Task serving;
    private readonly HttpClient http;
    private readonly NodeConfig config;
    private readonly Dictionary<string, string> retained;
    internal List<string> HelperRequests { get; } = [];

    internal NodeRetentionFixture(string profile, Guid resourceId, Func<string, Task> report)
    {
        this.profile = profile; this.report = report;
        ExecutionDirectory.EnsurePrivate(root);
        var application = profile == RepositoryApplicationProtocol.Profile;
        var policy = Path.Combine(root, "policy.json");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        File.WriteAllText(policy, application
            ? JsonSerializer.Serialize(new NodeApplicationPolicy(1, true, profile, resourceId, RepositoryApplicationProtocol.Operation), options)
            : JsonSerializer.Serialize(new NodeRepositoryPolicy(1, true, profile, resourceId, NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256), options));
        File.SetUnixFileMode(policy, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        config = new("synthetic", "https://core.invalid", "unused", "unused", "unused", policy,
            Path.Combine(root, "state"), root, new(policy, Path.Combine(root, "helper.sock"), UnixPeerIdentity.CurrentUserId, policy, policy));
        (application ? NodeApplicationPolicyLoader.Load(policy, UnixPeerIdentity.CurrentUserId).Allowed
            : NodeRepositoryPolicyLoader.Load(policy, UnixPeerIdentity.CurrentUserId).Allowed).Should().BeTrue();
        var source = new RepositorySourceSnapshot(1, resourceId, "example/retention", 1, new string('a', 40), "node-test-v1",
            new string('b', 64), ["src/example.js"], [new("src/example.js", "before\n")]);
        var evidenceRoot = Path.Combine(config.StateDirectory, application ? "application-receipts" : "repository-artifacts");
        ExecutionDirectory.EnsurePrivate(evidenceRoot);
        for (var index = 0; index < 32; index++)
        {
            var id = Guid.NewGuid();
            ExecutionProfile.Record(config.StateDirectory, id, profile);
            using var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "executions"), id);
            journal.Reserve(new string('c', 64), 1).Should().BeTrue();
            journal.Append(1, ExecutionStage.Unknown, DateTimeOffset.UtcNow, processStopped: false);
            var artifact = RepositoryArtifact.Capture(id, source, RepositorySnapshot.Digest(source), [new("src/example.js", "unreviewed\n")],
                new(source.TestRecipeSha256, "not-run", null, null, null, null), null);
            byte[] bytes;
            if (application)
            {
                var receipt = new RepositoryApplicationReceipt(1, id, 1, Guid.NewGuid(), new string('a', 64), resourceId,
                    Guid.NewGuid(), source.BaseRevision, "src/example.js", new string('c', 64), new string('d', 64), null, null,
                    "unknown", false, DateTimeOffset.UtcNow);
                RepositoryApplicationRules.Receipt(receipt).Should().BeTrue();
                bytes = JsonSerializer.SerializeToUtf8Bytes(receipt, RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
            }
            else bytes = JsonSerializer.SerializeToUtf8Bytes(artifact, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
            File.WriteAllBytes(Path.Combine(evidenceRoot, id.ToString("N") + (application ? ".pending" : ".json")), bytes);
        }
        retained = Snapshot();
        http = new(this) { BaseAddress = new Uri("https://core.invalid") };
        socket.Bind(new UnixDomainSocketEndPoint(config.Execution!.LauncherSocketPath)); socket.Listen(2);
        serving = ServeAsync();
    }

    internal async Task ReportClosedCapacityAsync()
    {
        var core = new ExecutionCoreClient(http);
        if (profile == RepositoryApplicationProtocol.Profile)
            await new ApplicationPoller(config, core, TimeProvider.System, NullLogger.Instance).RunAsync(stop.Token);
        else await new RepositoryPoller(config, core, TimeProvider.System, NullLogger.Instance).RunAsync(stop.Token);
        Snapshot().Should().BeEquivalentTo(retained, "capacity refusal preserves every intent, event and unreviewed/uncertain payload byte");
        Directory.GetDirectories(Path.Combine(config.StateDirectory, "executions")).Should().HaveCount(32);
        HelperRequests.Should().HaveCount(32).And.OnlyContain(kind => kind == "recover");
    }

    private Dictionary<string, string> Snapshot() => Directory.EnumerateFiles(config.StateDirectory, "*", SearchOption.AllDirectories)
        .Where(path => !path.EndsWith("repository-poller.lock", StringComparison.Ordinal) && !path.EndsWith("application-poller.lock", StringComparison.Ordinal))
        .ToDictionary(path => Path.GetRelativePath(config.StateDirectory, path), path => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));

    private async Task ServeAsync()
    {
        try
        {
            while (!stop.IsCancellationRequested)
            {
                using var peer = await socket.AcceptAsync(stop.Token);
                await using var channel = new ExecutionChannel(new NetworkStream(peer, ownsSocket: false));
                var request = JsonSerializer.Deserialize((await channel.ReadAsync(stop.Token))!, LocalExecutionJson.Default.LocalExecutionMessage)!;
                HelperRequests.Add(request.Kind);
                request.Kind.Should().Be("recover", "a full journal cannot probe or start another runtime");
                await channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(request with { Kind = "recovered", State = "Unknown", ProcessStopped = true },
                    LocalExecutionJson.Default.LocalExecutionMessage), stop.Token);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (request.Method == HttpMethod.Get)
            return new(HttpStatusCode.OK) { Content = new StringContent("[]") };
        request.RequestUri!.AbsolutePath.Should().EndWith("/availability");
        var body = await request.Content!.ReadAsStringAsync(ct);
        using var value = JsonDocument.Parse(body);
        value.RootElement.GetProperty("ready").GetBoolean().Should().BeFalse();
        value.RootElement.GetProperty("profile").GetString().Should().Be(profile);
        await report(body);
        stop.Cancel(); return new(HttpStatusCode.NoContent);
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel(); await serving; socket.Dispose(); http.Dispose(); stop.Dispose(); Directory.Delete(root, true);
    }
}
