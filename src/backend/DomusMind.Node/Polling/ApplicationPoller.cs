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
internal sealed class ApplicationPoller(NodeConfig config, ExecutionCoreClient core, TimeProvider clock, ILogger logger)
{
    private readonly NodeExecutionConfiguration settings = config.Execution!;
    private readonly string root = Path.Combine(config.StateDirectory, "executions");
    internal async Task RunAsync(CancellationToken ct)
    {
        var backoff = new Backoff(TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1), Random.Shared.NextDouble); var failures = 0;
        while (!ct.IsCancellationRequested)
        {
            try { await OwnedAsync(ct, () => failures = 0); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex) when (ex is IOException or HttpRequestException or JsonException or UnauthorizedAccessException
                or OperationCanceledException or System.Net.Sockets.SocketException or InvalidOperationException)
            {
                NodeLog.ExecutionPollFailed(logger, ex.GetType().Name);
                using var unavailable = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                try
                {
                    var policy = NodeApplicationPolicyLoader.Load(settings.ApplicationPolicyPath, settings.LauncherUserId);
                    await core.AdvertiseApplicationAsync(new(1, false, RepositoryApplicationProtocol.Profile, policy.Hash, null), unavailable.Token);
                }
                catch (Exception e) when (e is IOException or HttpRequestException or OperationCanceledException) { }
            }
            try { await Task.Delay(backoff.Next(++failures), clock, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
        }
    }
    private async Task OwnedAsync(CancellationToken ct, Action successfulCycle)
    {
        ExecutionDirectory.EnsurePrivate(root); var lockPath = Path.Combine(root, "application-poller.lock");
        if (Path.Exists(lockPath) && (File.GetAttributes(lockPath) & FileAttributes.ReparsePoint) != 0) throw new IOException("Invalid application lock.");
        using var exclusive = new FileStream(lockPath, new FileStreamOptions { Mode = FileMode.OpenOrCreate, Access = FileAccess.ReadWrite,
            Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
        foreach (var directory in Directory.EnumerateDirectories(root))
        {
            if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out var id)) throw new IOException("Execution storage requires reconciliation.");
            if (ExecutionProfile.Read(config.StateDirectory, id) != RepositoryApplicationProtocol.Profile) continue;
            using var journal = ExecutionJournal.Open(root, id); var intent = journal.ReadIntent() ?? throw new IOException("Application intent is unavailable.");
            var records = await core.RecoverApplicationAsync(id, ct); var record = records.SingleOrDefault();
            await ApplicationReceipts.RecoverAsync(config, core, id, record?.Generation ?? intent.Generation, record is not null, ct);
            if (record is not null)
            {
                if (record.AcknowledgedSequence > journal.ReadReceipts().Count) throw new IOException("Core acknowledgement exceeds local history.");
                if (record.AcknowledgedSequence >= journal.ReadAcknowledged()) journal.Acknowledge(record.AcknowledgedSequence);
            }
        }
        while (!ct.IsCancellationRequested)
        {
            foreach (var record in await core.RecoverApplicationAsync(null, ct))
            {
                if (!Directory.Exists(Path.Combine(root, record.ExecutionId.ToString("N"))) && Directory.EnumerateDirectories(root).Take(32).Count() >= 32)
                    throw new IOException("Execution history is full.");
                ExecutionProfile.Record(config.StateDirectory, record.ExecutionId, RepositoryApplicationProtocol.Profile);
                using (var journal = ExecutionJournal.Open(root, record.ExecutionId)) journal.Reserve(new string('0', 64), record.Generation);
                await ApplicationReceipts.RecoverAsync(config, core, record.ExecutionId, record.Generation, true, ct);
            }
            var policy = NodeApplicationPolicyLoader.Load(settings.ApplicationPolicyPath, settings.LauncherUserId);
            RepositoryApplicationTarget? target = null;
            if (policy.Allowed && Directory.EnumerateDirectories(root).Take(32).Count() < 32)
            {
                using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct); bound.CancelAfter(TimeSpan.FromSeconds(5));
                await using var launcher = await NodeLauncherConnection.ConnectAsync(settings, bound.Token, RepositoryApplicationProtocol.Profile);
                await launcher.SendAsync(new(1, "availability", Guid.Empty, 0, RepositoryApplicationProtocol.Profile), bound.Token);
                var response = await launcher.ReadAsync(bound.Token);
                if (response.Kind == "availability" && response.ExecutionId == Guid.Empty && response.Generation == 0 && response.Ready == true
                    && response.Body is not null) target = JsonSerializer.Deserialize(response.Body, RepositoryApplicationJson.Default.RepositoryApplicationTarget);
            }
            var ready = RepositoryApplicationRules.Target(target) && target!.TargetId == policy.TargetId;
            await core.AdvertiseApplicationAsync(new(1, ready, RepositoryApplicationProtocol.Profile, policy.Hash, ready ? target : null), ct);
            if (ready)
            {
                var delivery = await core.ClaimApplicationAsync(ct);
                if (delivery.ProtocolVersion != 1) throw new IOException("Application protocol differs.");
                if (delivery.Offer is { } offer) await new ApplicationAttempt(config, core, clock).RunAsync(offer, ct);
            }
            successfulCycle();
            await Task.Delay(TimeSpan.FromSeconds(1), clock, ct);
        }
    }
}
