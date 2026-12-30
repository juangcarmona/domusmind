using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Polling;

/// <summary>Separate from ordinary readings: one engine may wait for a model without occupying the request poller.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ExecutionPoller(NodeConfig config, ExecutionCoreClient core, ReadingRunner readers, TimeProvider clock, ILogger logger)
{
    private readonly string _root = Path.Combine(config.StateDirectory, "executions");
    private readonly NodeExecutionConfiguration _settings = config.Execution ?? throw new ArgumentException("Execution configuration is required.");

    internal async Task RunAsync(CancellationToken ct)
    {
        var failures = 0;
        var backoff = new Backoff(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1), Random.Shared.NextDouble);
        while (!ct.IsCancellationRequested)
        {
            try { await RunOwnedAsync(ct, () => failures = 0); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or HttpRequestException or JsonException or UnauthorizedAccessException
                or OperationCanceledException or System.Net.Sockets.SocketException or InvalidOperationException)
            {
                NodeLog.ExecutionPollFailed(logger, ex.GetType().Name);
                using var unavailable = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try { await AdvertiseAsync(false, string.Empty, unavailable.Token); }
                catch (Exception failure) when (failure is HttpRequestException or IOException or OperationCanceledException) { }
            }
            try { await Task.Delay(backoff.Next(++failures), clock, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
        }
    }

    private async Task RunOwnedAsync(CancellationToken ct, Action successfulCycle)
    {
        ExecutionDirectory.EnsurePrivate(_root);
        var lockPath = Path.Combine(_root, "poller.lock");
        if (Path.Exists(lockPath) && (File.GetAttributes(lockPath) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Execution writer lock is not a regular file.");
        using var exclusive = new FileStream(lockPath, new FileStreamOptions
        {
            Mode = FileMode.OpenOrCreate, Access = FileAccess.ReadWrite, Share = FileShare.None,
            UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
        });
        await RecoverLocalAsync(ct);
        while (!ct.IsCancellationRequested)
        {
            foreach (var record in await core.RecoverAsync(null, ct))
            {
                ReserveCleanup(record);
                await ExecutionRecovery.ConfirmAsync(_settings, core, record.ExecutionId, record.Generation, true, ct);
            }
            var readings = PolicyLoader.Load(config.PolicyPath);
            var policy = NodeExecutionPolicyLoader.Load(_settings.PolicyPath, readings, _settings.LauncherUserId);
            var ready = policy.Allowed && Directory.EnumerateDirectories(_root).Take(32).Count() < 32 && await LauncherReadyAsync(ct);
            await AdvertiseAsync(ready, policy.Hash, ct);
            if (ready)
            {
                var delivery = await core.ClaimAsync(ct);
                if (delivery.ProtocolVersion != NodeExecutionProtocol.Version) throw new IOException("Execution protocol differs.");
                if (delivery.Offer is { } offer) await new ExecutionAttempt(config, core, readers, clock, logger).RunAsync(offer, ct);
            }
            successfulCycle();
            await Task.Delay(TimeSpan.FromSeconds(3), clock, ct);
        }
    }

    private async Task RecoverLocalAsync(CancellationToken ct)
    {
        foreach (var directory in Directory.EnumerateDirectories(_root))
        {
            if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)) throw new IOException("Execution storage requires reconciliation.");
            if (ExecutionProfile.Read(config.StateDirectory, id) != NodeExecutionProtocol.Profile) continue;
            using var journal = ExecutionJournal.Open(_root, id);
            var intent = journal.ReadIntent() ?? throw new IOException("Execution intent requires reconciliation.");
            var receipts = journal.ReadReceipts();
            var records = await core.RecoverAsync(id, ct);
            if (records.Length > 1) throw new IOException("Recovery identity differs.");
            var record = records.SingleOrDefault();
            await ExecutionRecovery.ConfirmAsync(_settings, core, id, record?.Generation ?? intent.Generation, record is not null, ct);
            if (record is not null)
            {
                if (record.AcknowledgedSequence > receipts.Count) throw new IOException("Core acknowledgement exceeds local history.");
                if (record.AcknowledgedSequence >= journal.ReadAcknowledged()) journal.Acknowledge(record.AcknowledgedSequence);
            }
        }
    }

    private void ReserveCleanup(NodeExecutionRecovery record)
    {
        if (record.ExecutionId == Guid.Empty || record.Generation < 1) throw new IOException("Recovery identity is invalid.");
        if (!Directory.Exists(Path.Combine(_root, record.ExecutionId.ToString("N"))) && Directory.EnumerateDirectories(_root).Take(32).Count() >= 32)
            throw new IOException("Execution history is at capacity.");
        using var journal = ExecutionJournal.Open(_root, record.ExecutionId);
        journal.Reserve(new string('0', 64), record.Generation);
    }

    private async Task<bool> LauncherReadyAsync(CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(5));
        await using var launcher = await NodeLauncherConnection.ConnectAsync(_settings, bound.Token);
        await launcher.SendAsync(new(NodeExecutionProtocol.Version, "availability", Guid.Empty, 0, NodeExecutionProtocol.Profile), bound.Token);
        var reply = await launcher.ReadAsync(bound.Token);
        return reply.Kind == "availability" && reply.ExecutionId == Guid.Empty && reply.Generation == 0 && reply.Ready == true;
    }

    private Task AdvertiseAsync(bool ready, string hash, CancellationToken ct) => core.AdvertiseAsync(new(NodeExecutionProtocol.Version,
        NodeExecutionProtocol.Profile, NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256, hash, ready), ct);
}
