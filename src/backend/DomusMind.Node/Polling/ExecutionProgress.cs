using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>One writer persists the exact event before transmission. A lost acknowledgement replays the original identity.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ExecutionProgress(ExecutionJournal journal, ExecutionCoreClient core, Guid id, long generation, SemaphoreSlim mutations)
{
    private long _acknowledged = journal.ReadAcknowledged();
    internal long Acknowledged => Interlocked.Read(ref _acknowledged);
    internal SemaphoreSlim Mutations => mutations;

    internal async Task AppendAsync(ExecutionStage stage, bool stopped, CancellationToken ct)
    {
        journal.Append(generation, stage, DateTimeOffset.UtcNow, stopped);
        await ReplayAsync(ct);
    }

    internal async Task ReplayAsync(CancellationToken ct)
    {
        await mutations.WaitAsync(ct);
        try { await ReplayCoreAsync(ct); }
        finally { mutations.Release(); }
    }

    private async Task ReplayCoreAsync(CancellationToken ct)
    {
        foreach (var receipt in journal.ReadReceipts().Where(row => row.Sequence > Acknowledged))
        {
            var response = await core.ReportAsync(id, new(receipt.Sequence, receipt.Generation, receipt.Stage.ToString(),
                receipt.ProcessStopped, receipt.ObservedAt), ct);
            if (response.Sequence < receipt.Sequence || response.Sequence > journal.ReadReceipts().Count)
                throw new IOException("Execution acknowledgement differs.");
            journal.Acknowledge(receipt.Sequence);
            Interlocked.Exchange(ref _acknowledged, receipt.Sequence);
        }
    }
}
