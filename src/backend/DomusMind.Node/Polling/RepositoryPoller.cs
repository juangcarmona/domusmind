using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Polling;

[SupportedOSPlatform("linux")]
internal sealed class RepositoryPoller(NodeConfig config, ExecutionCoreClient core, TimeProvider clock, ILogger logger)
{
    private readonly NodeExecutionConfiguration settings = config.Execution!;
    private readonly string root = Path.Combine(config.StateDirectory, "executions");

    internal async Task RunAsync(CancellationToken ct)
    {
        var backoff = new Backoff(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1), Random.Shared.NextDouble);
        var failures = 0;
        while (!ct.IsCancellationRequested)
        {
            try { await OwnedAsync(ct, () => failures = 0); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or HttpRequestException or JsonException or UnauthorizedAccessException
                or OperationCanceledException or System.Net.Sockets.SocketException or InvalidOperationException)
            {
                NodeLog.ExecutionPollFailed(logger, ex.GetType().Name);
                using var unavailable = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try { await AdvertiseAsync(null, new(false, Guid.Empty, ""), unavailable.Token); }
                catch (Exception e) when (e is IOException or HttpRequestException or OperationCanceledException) { }
            }
            try { await Task.Delay(backoff.Next(++failures), clock, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
        }
    }

    private async Task OwnedAsync(CancellationToken ct, Action successfulCycle)
    {
        ExecutionDirectory.EnsurePrivate(root);
        var lockPath = Path.Combine(root, "repository-poller.lock");
        if (Path.Exists(lockPath) && (File.GetAttributes(lockPath) & FileAttributes.ReparsePoint) != 0) throw new IOException("Invalid preparation lock.");
        using var exclusive = new FileStream(lockPath, new FileStreamOptions { Mode = FileMode.OpenOrCreate, Access = FileAccess.ReadWrite,
            Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
        foreach (var directory in Directory.EnumerateDirectories(root))
        {
            if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)) throw new IOException("Execution storage requires reconciliation.");
            if (ExecutionProfile.Read(config.StateDirectory, id) != RepositoryPreparationProtocol.Profile) continue;
            using var journal = ExecutionJournal.Open(root, id);
            var intent = journal.ReadIntent() ?? throw new IOException("Preparation intent is unavailable.");
            var records = await core.RecoverRepositoryAsync(id, ct);
            var record = records.SingleOrDefault();
            await RecoverAsync(id, record?.Generation ?? intent.Generation, record is not null, ct);
            if (record is not null)
            {
                if (record.AcknowledgedSequence > journal.ReadReceipts().Count) throw new IOException("Core acknowledgement exceeds local history.");
                if (record.AcknowledgedSequence >= journal.ReadAcknowledged()) journal.Acknowledge(record.AcknowledgedSequence);
            }
        }
        while (!ct.IsCancellationRequested)
        {
            foreach (var record in await core.RecoverRepositoryAsync(null, ct))
            {
                ExecutionProfile.Record(config.StateDirectory, record.ExecutionId, RepositoryPreparationProtocol.Profile);
                if (!Directory.Exists(Path.Combine(root, record.ExecutionId.ToString("N"))) && Directory.EnumerateDirectories(root).Take(32).Count() >= 32)
                    throw new IOException("Execution history is full.");
                using (var journal = ExecutionJournal.Open(root, record.ExecutionId)) journal.Reserve(new string('0', 64), record.Generation);
                await RecoverAsync(record.ExecutionId, record.Generation, true, ct);
            }
            var policy = NodeRepositoryPolicyLoader.Load(settings.RepositoryPolicyPath, settings.LauncherUserId);
            var available = policy.Allowed && Directory.EnumerateDirectories(root).Take(32).Count() < 32 ? await ReadyAsync(ct) : null;
            var ready = available is { Ready: true } && available.Workspace?.WorkspaceId == policy.WorkspaceId;
            await AdvertiseAsync(ready ? available : null, policy, ct);
            if (ready)
            {
                var delivery = await core.ClaimRepositoryAsync(ct);
                if (delivery.ProtocolVersion != 1) throw new IOException("Preparation protocol differs.");
                if (delivery.Offer is { } offer) await new RepositoryAttempt(config, core, clock, logger).RunAsync(offer, ct);
            }
            successfulCycle();
            await Task.Delay(TimeSpan.FromSeconds(3), clock, ct);
        }
    }

    private async Task RecoverAsync(Guid id, long generation, bool report, CancellationToken ct)
    {
        await ExecutionRecovery.ConfirmAsync(settings, core, id, generation, report, ct, RepositoryPreparationProtocol.Profile);
        if (report) await RepositoryArtifacts.RecoverAsync(config, core, id, generation, ct);
    }

    private async Task<RepositoryLauncherAvailability?> ReadyAsync(CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct); bound.CancelAfter(TimeSpan.FromSeconds(5));
        await using var launcher = await NodeLauncherConnection.ConnectAsync(settings, bound.Token, RepositoryPreparationProtocol.Profile);
        await launcher.SendAsync(new(1, "availability", Guid.Empty, 0, RepositoryPreparationProtocol.Profile), bound.Token);
        var response = await launcher.ReadAsync(bound.Token);
        if (response.Kind != "availability" || response.ExecutionId != Guid.Empty || response.Generation != 0 || response.Body is not { Length: <= 16384 }) return null;
        var available = JsonSerializer.Deserialize(response.Body, RepositoryPreparationJson.Default.RepositoryLauncherAvailability);
        return available is { Ready: true } && RepositoryWorkspaceRules.Valid(available.Workspace)
            && RepositoryWorkspaceRules.Hex(available.RuntimeSha256, 64) ? available : null;
    }

    private Task AdvertiseAsync(RepositoryLauncherAvailability? available, NodeRepositoryPolicyState policy, CancellationToken ct) =>
        core.AdvertiseRepositoryAsync(new(1, available is not null, RepositoryPreparationProtocol.Profile,
            NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256, policy.Hash, available?.Workspace, available?.RuntimeSha256 ?? ""), ct);
}
