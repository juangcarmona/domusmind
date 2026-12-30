using System.Net;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Polling;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Actual node attempts and Unix transport; HTTP requests drive Core's production aggregate transitions.
/// No resident node, engine, database or production permission is used.</summary>
[SupportedOSPlatform("linux")]
internal sealed class NodeAttemptFixture : HttpMessageHandler, IAsyncDisposable
{
    private readonly string root = Path.Combine("/tmp", "dm-attempt-" + Guid.NewGuid().ToString("N"));
    private readonly Socket listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private readonly CancellationTokenSource stop = new(TimeSpan.FromSeconds(15));
    private readonly List<Task> connections = [];
    private readonly Task serving;
    private readonly HttpClient http;
    private readonly string state;
    private readonly string? body;
    internal NodeConfig Config { get; }
    internal NodeExecution Execution { get; }
    internal NodeExecutionOffer Offer { get; }
    internal List<NodeExecutionEvent> Events { get; } = [];
    internal List<string> HelperRequests { get; } = [];
    internal StringWriter Logs { get; } = new();
    internal Guid WorkspaceId { get; } = Guid.NewGuid();
    internal Guid TargetId { get; } = Guid.NewGuid();
    private readonly JsonLineLoggerProvider logging;

    internal NodeAttemptFixture(string profile, string state, string? body)
    {
        this.state = state; this.body = body;
        ExecutionDirectory.EnsurePrivate(root);
        var readings = Write("readings.json", new { version = "1", readings = new[] { new { id = "memory" }, new { id = "load" }, new { id = "uptime" } }, actions = Array.Empty<object>() });
        var diagnosis = Write("diagnosis.json", new NodeExecutionPolicy(1, true, NodeExecutionProtocol.Profile,
            NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256));
        var repository = Write("repository.json", new NodeRepositoryPolicy(1, true, RepositoryPreparationProtocol.Profile,
            WorkspaceId, NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256));
        var application = Write("application.json", new NodeApplicationPolicy(1, true, RepositoryApplicationProtocol.Profile,
            TargetId, RepositoryApplicationProtocol.Operation));
        Config = new("synthetic", "https://core.invalid", "unused", "unused", "unused", readings,
            Path.Combine(root, "state"), root, new(diagnosis, Path.Combine(root, "launcher.sock"), UnixPeerIdentity.CurrentUserId, repository, application));
        var now = DateTimeOffset.UtcNow;
        Execution = new() { Id = Guid.NewGuid(), TargetNodeId = Guid.NewGuid(), NotAfter = now.AddMinutes(1), ProfileId = profile };
        Execution.Claim(now, TimeSpan.FromSeconds(15)).Should().BeTrue();
        var app = profile == RepositoryApplicationProtocol.Profile;
        Offer = new(Execution.Id, Execution.Generation, Execution.TargetNodeId, profile,
            app ? RepositoryApplicationProtocol.Operation : NodeExecutionProtocol.EngineVersion, new string('a', 64),
            app ? RepositoryApplicationProtocol.Operation : "Synthetic question", Execution.LeaseUntil!.Value, Execution.NotAfter);
        http = new(this) { BaseAddress = new Uri("https://core.invalid") };
        logging = new(Logs, TimeProvider.System, "synthetic", "test");
        listener.Bind(new UnixDomainSocketEndPoint(Config.Execution!.LauncherSocketPath)); listener.Listen(4);
        serving = ServeAsync();
    }

    internal async Task RunAsync()
    {
        var core = new ExecutionCoreClient(http);
        var logger = logging.CreateLogger("DomusMind.Node.Test");
        if (Offer.Profile == NodeExecutionProtocol.Profile)
        {
            var readers = new ReadingRunner(new FakeProbe(), new FakeUnitControl(), Samples.Reporter());
            await new ExecutionAttempt(Config, core, readers, TimeProvider.System, logger).RunAsync(Offer, stop.Token);
        }
        else if (Offer.Profile == RepositoryPreparationProtocol.Profile)
        {
            var policy = NodeRepositoryPolicyLoader.Load(Config.Execution!.RepositoryPolicyPath, UnixPeerIdentity.CurrentUserId);
            policy.Allowed.Should().BeTrue();
            await new RepositoryAttempt(Config, core, TimeProvider.System, logger).RunAsync(
                new(Offer, WorkspaceId, new string('a', 64), new string('b', 64), policy.Hash, new string('c', 64)), stop.Token);
        }
        else
        {
            var policy = NodeApplicationPolicyLoader.Load(Config.Execution!.ApplicationPolicyPath, UnixPeerIdentity.CurrentUserId);
            policy.Allowed.Should().BeTrue();
            await new ApplicationAttempt(Config, core, TimeProvider.System).RunAsync(new(Offer, Guid.NewGuid(), new string('a', 64),
                TargetId, Guid.NewGuid(), new string('b', 64), policy.Hash, new string('c', 64), new string('d', 64)), stop.Token);
        }
    }

    private string Write<T>(string name, T value)
    {
        var path = Path.Combine(root, name);
        File.WriteAllText(path, JsonSerializer.Serialize(value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        return path;
    }

    internal Task RecoverApplicationAsync() => ApplicationReceipts.RecoverAsync(Config, new ExecutionCoreClient(http),
        Offer.ExecutionId, Offer.Generation, true, stop.Token);

    private async Task ServeAsync()
    {
        try
        {
            while (!stop.IsCancellationRequested)
                connections.Add(ReplyAsync(await listener.AcceptAsync(stop.Token)));
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    }

    private async Task ReplyAsync(Socket socket)
    {
        await using var channel = new ExecutionChannel(new NetworkStream(socket, ownsSocket: true));
        var bytes = await channel.ReadAsync(stop.Token) ?? throw new IOException("Missing test helper request.");
        var request = JsonSerializer.Deserialize(bytes, LocalExecutionJson.Default.LocalExecutionMessage)!;
        lock (HelperRequests) HelperRequests.Add(request.Kind);
        var response = new LocalExecutionMessage(1, request.Kind switch
        {
            "start" => "finished", "artifact" => "artifact-unavailable", "recover" => "recovered",
            _ => throw new IOException("Unexpected test helper request.")
        }, request.ExecutionId, request.Generation, request.Profile, Body: request.Kind == "start" ? body : null,
            ProcessStopped: true, State: state);
        await channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(response, LocalExecutionJson.Default.LocalExecutionMessage), stop.Token);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.AbsolutePath;
        if (path.EndsWith("/events", StringComparison.Ordinal))
        {
            var value = JsonSerializer.Deserialize<NodeExecutionEvent>(await request.Content!.ReadAsStringAsync(ct), Json)!;
            var accepted = Execution.Record(value.Sequence, value.Generation, Enum.Parse<ExecutionState>(value.State), value.ProcessStopped,
                value.ObservedAt, DateTimeOffset.UtcNow);
            if (!accepted) return new(HttpStatusCode.Conflict);
            Events.Add(value); return Response(new NodeExecutionAcknowledgement(value.Sequence));
        }
        if (path.EndsWith("/heartbeat", StringComparison.Ordinal))
        {
            var renewed = Execution.Renew(Offer.Generation, DateTimeOffset.UtcNow, TimeSpan.FromSeconds(15));
            return Response(new NodeExecutionContinuation(renewed, Execution.StopRequested, Execution.LeaseUntil, Execution.LastSequence));
        }
        if (path.EndsWith("/stopped", StringComparison.Ordinal))
        {
            Execution.MarkUnknown(DateTimeOffset.UtcNow); Execution.ReconcileStopped(Offer.Generation, DateTimeOffset.UtcNow);
            return new(HttpStatusCode.NoContent);
        }
        throw new IOException("Unexpected node HTTP request: " + path);
    }

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private static HttpResponseMessage Response<T>(T value) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value, Json)) };

    public async ValueTask DisposeAsync()
    {
        stop.Cancel(); await serving; await Task.WhenAll(connections);
        listener.Dispose(); http.Dispose(); logging.Dispose(); stop.Dispose();
        Directory.Delete(root, true);
    }
}
