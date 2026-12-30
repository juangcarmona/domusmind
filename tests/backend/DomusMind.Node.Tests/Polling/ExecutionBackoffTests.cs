using System.Net;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Polling;
using DomusMind.Node.Readers;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Node.Tests.Polling;

[SupportedOSPlatform("linux")]
public sealed class ExecutionBackoffTests
{
    private sealed class LinuxFactAttribute : FactAttribute
    {
        public LinuxFactAttribute() { if (!OperatingSystem.IsLinux()) Skip = "Linux private execution storage."; }
    }

    [LinuxFact]
    public Task Diagnosis_failures_separated_by_successful_cycles_always_use_the_first_retry_window() =>
        RunAsync((config, core, clock, ct) => new ExecutionPoller(config, core,
            new ReadingRunner(new FakeProbe(), new FakeUnitControl(),
                new ResultReporter("synthetic", clock, new NodeMetrics(), NullLogger.Instance)), clock, NullLogger.Instance).RunAsync(ct));

    [LinuxFact]
    public Task Preparation_failures_separated_by_successful_cycles_always_use_the_first_retry_window() =>
        RunAsync((config, core, clock, ct) => new RepositoryPoller(config, core, clock, NullLogger.Instance).RunAsync(ct));

    [LinuxFact]
    public Task Application_failures_separated_by_successful_cycles_always_use_the_first_retry_window() =>
        RunAsync((config, core, clock, ct) => new ApplicationPoller(config, core, clock, NullLogger.Instance).RunAsync(ct));

    private static async Task RunAsync(Func<NodeConfig, ExecutionCoreClient, TimeProvider, CancellationToken, Task> run)
    {
        var root = Path.Combine("/tmp", "dm-review-backoff-" + Guid.NewGuid().ToString("N"));
        ExecutionDirectory.EnsurePrivate(root);
        using var stopping = new CancellationTokenSource();
        using var handler = new IntermittentCore(stopping);
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://core.invalid") };
        var clock = new ImmediateClock(handler);
        var config = new NodeConfig("synthetic", "https://core.invalid", "unused", "unused", "unused",
            Path.Combine(root, "readings.json"), root, root,
            new(Path.Combine(root, "execution.json"), Path.Combine(root, "launcher.sock"), UnixPeerIdentity.CurrentUserId,
                Path.Combine(root, "repository.json"), Path.Combine(root, "application.json")));
        try
        {
            await run(config, new ExecutionCoreClient(http), clock, stopping.Token).WaitAsync(TimeSpan.FromSeconds(10));
            var retries = clock.Delays.Where(x => x.Call % 2 == 1).Select(x => x.Delay).ToArray();
            retries.Should().HaveCount(3);
            retries.Should().OnlyContain(delay => delay >= TimeSpan.FromSeconds(2.5) && delay <= TimeSpan.FromSeconds(5),
                "each failure follows a completed good cycle; a third accumulated failure is at least ten seconds even with minimum jitter");
        }
        finally { Directory.Delete(root, true); }
    }

    private sealed class IntermittentCore(CancellationTokenSource stopping) : HttpMessageHandler
    {
        internal int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Method != HttpMethod.Get) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
            Calls++;
            if (Calls == 6) { stopping.Cancel(); return Task.FromCanceled<HttpResponseMessage>(stopping.Token); }
            if (Calls % 2 == 1) throw new HttpRequestException("Synthetic interrupted poll");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]") });
        }
    }

    private sealed class ImmediateClock(IntermittentCore core) : TimeProvider
    {
        internal List<(int Call, TimeSpan Delay)> Delays { get; } = [];
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Delays.Add((core.Calls, dueTime));
            var timer = new ImmediateTimer();
            ThreadPool.QueueUserWorkItem(_ => { if (!timer.Disposed) callback(state); });
            return timer;
        }
        private sealed class ImmediateTimer : ITimer
        {
            internal volatile bool Disposed;
            public bool Change(TimeSpan dueTime, TimeSpan period) => false;
            public void Dispose() => Disposed = true;
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }
}
