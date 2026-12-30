using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>Authority renewal stays responsive while the separate model channel awaits inference.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ExecutionLeasePump(ExecutionCoreClient core, NodeExecutionOffer offer, ExecutionProgress progress,
    ExecutionLeaseWindow lease, Func<bool> locallyAllowed, TimeProvider clock)
{
    internal async Task<int> RenewAsync(CancellationToken ct)
    {
        if (!locallyAllowed()) throw new IOException("Local execution permission changed.");
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(3));
        await progress.Mutations.WaitAsync(bound.Token);
        NodeExecutionContinuation renewal;
        try { renewal = await core.RenewAsync(offer.ExecutionId, new(offer.Generation, progress.Acknowledged), bound.Token); }
        finally { progress.Mutations.Release(); }
        if (!renewal.Continue || renewal.StopRequested || renewal.LeaseUntil is null) throw new IOException("Execution authority ended.");
        var remaining = Math.Min((renewal.LeaseUntil.Value - clock.GetUtcNow()).TotalMilliseconds,
            (offer.NotAfter - clock.GetUtcNow()).TotalMilliseconds);
        var grant = (int)Math.Min(NodeExecutionProtocol.LeaseSeconds * 1000, remaining);
        if (grant <= 0 || !lease.TryRenew(TimeSpan.FromMilliseconds(grant))) throw new IOException("Execution lease expired.");
        return grant;
    }

    internal async Task RunAsync(NodeLauncherConnection launcher, CancellationTokenSource models, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(3), clock, ct);
                var granted = await RenewAsync(ct);
                await launcher.SendAsync(new(NodeExecutionProtocol.Version, "renew", offer.ExecutionId, offer.Generation,
                    NodeExecutionProtocol.Profile, LeaseMilliseconds: granted), ct);
            }
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException or OperationCanceledException or System.Net.Sockets.SocketException
            or System.Text.Json.JsonException or InvalidOperationException)
        {
            models.Cancel();
            if (!ct.IsCancellationRequested)
            {
                using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                try { await launcher.SendAsync(new(NodeExecutionProtocol.Version, "stop", offer.ExecutionId, offer.Generation,
                    NodeExecutionProtocol.Profile), stop.Token); }
                catch (Exception failure) when (failure is IOException or OperationCanceledException or ObjectDisposedException) { }
            }
        }
    }
}
