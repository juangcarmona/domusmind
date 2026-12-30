using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One non-relaunchable file operation. Recovery observes durable evidence and never calls the effect again.</summary>
[SupportedOSPlatform("linux")]
internal static class ApplicationSession
{
    internal static async Task RunAsync(LauncherConfiguration config, ExecutionChannel channel, LocalExecutionMessage start,
        RepositoryApplicationBinding binding, CancellationToken ct)
    {
        using var journal = ExecutionJournal.Open(ApplicationRecords.JournalRoot(config), start.ExecutionId);
        if (!journal.Reserve(start.SpecificationDigest!, start.Generation))
        {
            if (journal.ReadIntent()?.Generation == start.Generation)
            {
                var previous = await ApplicationRecords.RecoverAsync(config, start.ExecutionId, ct);
                await Finished(channel, start, previous, ct, ApplicationRecords.RefusedBeforeEffect(journal));
            }
            return;
        }
        RepositoryApplicationReceipt? receipt = null;
        var lease = new ExecutionLeaseWindow(TimeProvider.System, TimeSpan.FromSeconds(RepositoryApplicationProtocol.MaximumRuntimeSeconds),
            TimeSpan.FromSeconds(NodeExecutionProtocol.LeaseSeconds));
        lease.TryRenew(TimeSpan.FromMilliseconds(start.LeaseMilliseconds!.Value));
        using var operation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        operation.CancelAfter(TimeSpan.FromSeconds(RepositoryApplicationProtocol.MaximumRuntimeSeconds));
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var control = new LauncherControl(channel, start, lease, operation);
        var reader = control.ReadAsync(reading.Token);
        try
        {
            var target = ApplicationInstallation.Load(config);
            var artifact = ApplicationLauncher.Prepared(config, binding);
            if (target is null || artifact is null || target.Target.TargetId != binding.TargetId || target.Target.Revision != binding.TargetRevision
                || target.Target.RuntimeSha256 != binding.RuntimeSha256
                || ApplicationLauncher.Unresolved(config, target.Target, start.ExecutionId)
                || !await LauncherReadiness.CheckApplicationAsync(config, operation.Token)) return;
            var intent = new RepositoryApplicationIntent(1, start.ExecutionId, start.Generation, start.SpecificationDigest!,
                binding, target.Target with { CurrentSha256 = binding.BeforeSha256 }, DateTimeOffset.UtcNow);
            await ApplicationRecords.IntentAsync(config, intent, operation.Token);
            journal.Append(start.Generation, ExecutionStage.Running, DateTimeOffset.UtcNow);
            await control.SendAsync("running", operation.Token);
            receipt = await ApplicationFileReplace.RunAsync(config, target, start.ExecutionId, start.Generation, binding, artifact,
                () => lease.IsLive && !reader.IsCompleted && !operation.IsCancellationRequested, operation.Token);
            // A completed effect is saved even if cancellation raced with the return from the filesystem.
            using var persist = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            await ApplicationRecords.ReceiptAsync(config, receipt, persist.Token);
            journal.Append(start.Generation, receipt.Outcome == "applied" ? ExecutionStage.Succeeded
                : receipt.Outcome == "refused" ? ExecutionStage.Refused : ExecutionStage.Unknown, DateTimeOffset.UtcNow, processStopped: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException
            or OperationCanceledException or System.Net.Sockets.SocketException)
        {
            // No second call to the file effect. A missing durable result is recovered as Unknown.
            receipt = null;
        }
        finally
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            try
            {
                var refused = ApplicationRecords.Intent(config, start.ExecutionId) is null;
                if (refused && !ApplicationRecords.RefusedBeforeEffect(journal))
                    journal.Append(start.Generation, ExecutionStage.Refused, DateTimeOffset.UtcNow, processStopped: true);
                receipt = await ApplicationRecords.RecoverAsync(config, start.ExecutionId, cleanup.Token);
                await Finished(channel, start, receipt, cleanup.Token, refused);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or OperationCanceledException
                or System.Net.Sockets.SocketException or ObjectDisposedException) { }
            // Cancelling a partial frame deliberately poisons the duplex channel. Deliver the terminal frame first.
            reading.Cancel();
            try { await reader; }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or JsonException or InvalidOperationException
                or System.Net.Sockets.SocketException or ObjectDisposedException) { }
        }
    }

    private static Task Finished(ExecutionChannel channel, LocalExecutionMessage start, RepositoryApplicationReceipt? receipt, CancellationToken ct, bool refused = false) =>
        ApplicationLauncher.Reply(channel, new(1, "finished", start.ExecutionId, start.Generation, RepositoryApplicationProtocol.Profile,
            Body: receipt is null ? null : JsonSerializer.Serialize(receipt, RepositoryApplicationJson.Default.RepositoryApplicationReceipt),
            ProcessStopped: true, State: receipt?.Outcome switch { "applied" => "Succeeded", "refused" => "Refused", _ => refused ? "Refused" : "Unknown" }), ct);
}
