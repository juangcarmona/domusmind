using System.Net;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Polling;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class ExecutionProgressTests
{
    [LinuxFact]
    public async Task A_replayed_prefix_keeps_original_event_identity_even_when_the_core_already_acknowledges_a_later_event()
    {
        var root = Path.Combine(Path.GetTempPath(), "domusmind-660-replay-" + Guid.NewGuid().ToString("N"));
        try
        {
            var id = Guid.NewGuid();
            using var journal = ExecutionJournal.Open(root, id);
            journal.Reserve(new string('a', 64), 7);
            var first = journal.Append(7, ExecutionStage.Starting, DateTimeOffset.UtcNow.AddSeconds(-1));
            var second = journal.Append(7, ExecutionStage.Unknown, DateTimeOffset.UtcNow, true);
            using var handler = new Handler();
            using var http = new HttpClient(handler) { BaseAddress = new Uri("https://core.invalid") };
            using var mutations = new SemaphoreSlim(1, 1);
            var progress = new ExecutionProgress(journal, new ExecutionCoreClient(http), id, 7, mutations);
            await progress.ReplayAsync(CancellationToken.None);
            handler.Events.Should().Equal(new NodeExecutionEvent(first.Sequence, 7, "Starting", false, first.ObservedAt),
                new NodeExecutionEvent(second.Sequence, 7, "Unknown", true, second.ObservedAt));
            journal.ReadAcknowledged().Should().Be(2);
            journal.ReadReceipts().Should().HaveCount(2);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private sealed class Handler : HttpMessageHandler
    {
        internal List<NodeExecutionEvent> Events { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Events.Add(JsonSerializer.Deserialize(await request.Content!.ReadAsStringAsync(ct), NodeExecutionJson.Default.NodeExecutionEvent)!);
            return new(HttpStatusCode.OK) { Content = new StringContent("{\"sequence\":2}") };
        }
    }

    private sealed class LinuxFactAttribute : FactAttribute
    {
        public LinuxFactAttribute()
        {
            if (!OperatingSystem.IsLinux()) Skip = "Linux durable execution outbox.";
        }
    }
}
