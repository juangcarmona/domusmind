using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

[SupportedOSPlatform("linux")]
internal sealed class ApplicationAttempt(NodeConfig config, ExecutionCoreClient core, TimeProvider clock)
{
    internal async Task RunAsync(RepositoryApplicationOffer application, CancellationToken ct)
    {
        var offer = application.Execution ?? throw new IOException("Application execution is missing.");
        var settings = config.Execution!;
        var binding = new RepositoryApplicationBinding(application.PreparationExecutionId, application.ArtifactSha256, application.TargetId,
            application.TargetRevision, application.RuntimeSha256, application.BeforeSha256, application.AfterSha256);
        if (!RepositoryApplicationRules.Binding(binding) || !RepositoryWorkspaceRules.Hex(application.PolicyHash, 64)
            || offer.Profile != RepositoryApplicationProtocol.Profile || offer.EngineVersion != RepositoryApplicationProtocol.Operation
            || offer.Instruction != RepositoryApplicationProtocol.Operation || offer.ExecutionId == Guid.Empty || offer.TargetNodeId == Guid.Empty
            || offer.Generation <= 0 || offer.NotAfter <= clock.GetUtcNow() || offer.LeaseUntil <= clock.GetUtcNow()
            || offer.LeaseUntil > offer.NotAfter || !RepositoryWorkspaceRules.Hex(offer.SpecificationDigest, 64)) throw new IOException("Application offer is invalid.");
        ExecutionProfile.Record(config.StateDirectory, offer.ExecutionId, offer.Profile);
        using var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "executions"), offer.ExecutionId);
        if (!journal.Reserve(offer.SpecificationDigest, offer.Generation))
        { await ApplicationReceipts.RecoverAsync(config, core, offer.ExecutionId, offer.Generation, true, ct); return; }
        using var mutations = new SemaphoreSlim(1, 1);
        var progress = new ExecutionProgress(journal, core, offer.ExecutionId, offer.Generation, mutations);
        using var authority = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var pulsing = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Task? pulse = null; NodeLauncherConnection? launcher = null; var completed = false;
        bool Allowed()
        {
            var p = NodeApplicationPolicyLoader.Load(settings.ApplicationPolicyPath, settings.LauncherUserId);
            return p.Allowed && p.TargetId == application.TargetId && p.Hash == application.PolicyHash;
        }
        try
        {
            if (!Allowed()) throw new IOException("Local application permission differs.");
            launcher = await NodeLauncherConnection.ConnectAsync(settings, ct, offer.Profile);
            await progress.AppendAsync(ExecutionStage.Starting, false, ct);
            var lifetime = offer.NotAfter - clock.GetUtcNow();
            if (lifetime <= TimeSpan.Zero) throw new IOException("Application expired.");
            var lease = new ExecutionLeaseWindow(clock, lifetime < TimeSpan.FromSeconds(10) ? lifetime : TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(15));
            var pump = new ExecutionLeasePump(core, offer, progress, lease, Allowed, clock);
            var grant = await pump.RenewAsync(ct);
            await launcher.SendAsync(new(1, "start", offer.ExecutionId, offer.Generation, offer.Profile, offer.SpecificationDigest,
                LeaseMilliseconds: grant, Body: JsonSerializer.Serialize(binding, RepositoryApplicationJson.Default.RepositoryApplicationBinding)), ct);
            pulse = pump.RunAsync(launcher, authority, pulsing.Token);
            using var receiving = CancellationTokenSource.CreateLinkedTokenSource(ct); receiving.CancelAfter(TimeSpan.FromSeconds(15));
            while (true)
            {
                var message = await launcher.ReadAsync(receiving.Token);
                if (message.ExecutionId != offer.ExecutionId || message.Generation != offer.Generation) throw new IOException("Application identity differs.");
                if (message.Kind == "running") { await progress.AppendAsync(ExecutionStage.Running, false, receiving.Token); continue; }
                if (message.Kind != "finished" || message.ProcessStopped != true) throw new IOException("Unsupported application progress.");
                // Stopping the pulse intentionally cancels its shared signal; capture actual prior loss separately.
                var authorityLost = authority.IsCancellationRequested;
                pulsing.Cancel(); if (pulse is not null) await pulse;
                var receipt = message.Body is null ? null : JsonSerializer.Deserialize(message.Body, RepositoryApplicationJson.Default.RepositoryApplicationReceipt);
                if (receipt is not null)
                {
                    if (!RepositoryApplicationRules.Receipt(receipt) || receipt.ExecutionId != offer.ExecutionId || receipt.Generation != offer.Generation
                        || receipt.PreparationExecutionId != binding.PreparationExecutionId || receipt.ArtifactSha256 != binding.ArtifactSha256
                        || receipt.TargetId != binding.TargetId || receipt.TargetRevision != binding.TargetRevision
                        || receipt.BeforeSha256 != binding.BeforeSha256 || receipt.AfterSha256 != binding.AfterSha256) throw new IOException("Application result differs.");
                    await ApplicationReceipts.RetainAsync(config, receipt, receiving.Token);
                }
                var attached = receipt is not null && (await core.ApplicationReceiptAsync(offer.ExecutionId, new(offer.Generation, receipt), receiving.Token)).ReceiptAttached;
                var stage = message.State == "Succeeded" && receipt?.Outcome == "applied" && attached && Allowed() && !authorityLost
                    ? ExecutionStage.Succeeded : message.State == "Refused" && receipt is null ? ExecutionStage.Failed
                    : receipt?.Outcome == "refused" ? ExecutionStage.Failed : ExecutionStage.Unknown;
                await progress.AppendAsync(stage, true, receiving.Token); completed = true; return;
            }
        }
        finally
        {
            pulsing.Cancel(); authority.Cancel();
            try { if (pulse is not null) await pulse; }
            finally
            {
                if (launcher is not null) await launcher.DisposeAsync();
                if (!completed)
                {
                    using var recovery = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    await ApplicationReceipts.RecoverAsync(config, core, offer.ExecutionId, offer.Generation, true, recovery.Token);
                }
            }
        }
    }
}
