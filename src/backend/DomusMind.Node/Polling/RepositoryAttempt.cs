using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Polling;

[SupportedOSPlatform("linux")]
internal sealed class RepositoryAttempt(NodeConfig config, ExecutionCoreClient core, TimeProvider clock, ILogger logger)
{
    internal async Task RunAsync(RepositoryPreparationOffer preparation, CancellationToken ct)
    {
        var offer = preparation.Execution ?? throw new IOException("Preparation execution is missing.");
        var settings = config.Execution!;
        if (preparation.WorkspaceId == Guid.Empty || offer.TargetNodeId == Guid.Empty || !RepositoryWorkspaceRules.Hex(preparation.TestRecipeSha256, 64)
            || offer.Profile != RepositoryPreparationProtocol.Profile || offer.ExecutionId == Guid.Empty || offer.Generation <= 0
            || offer.EngineVersion != NodeExecutionProtocol.EngineVersion || offer.NotAfter <= clock.GetUtcNow()
            || offer.LeaseUntil <= clock.GetUtcNow() || offer.LeaseUntil > offer.NotAfter
            || !RepositoryWorkspaceRules.Hex(offer.SpecificationDigest, 64) || !RepositoryWorkspaceRules.Hex(preparation.SourceSha256, 64)
            || !RepositoryWorkspaceRules.Hex(preparation.RuntimeSha256, 64) || !RepositoryWorkspaceRules.Hex(preparation.PolicyHash, 64)
            || offer.Instruction is not { Length: > 0 and <= 4096 }) throw new IOException("Preparation offer is invalid.");
        ExecutionProfile.Record(config.StateDirectory, offer.ExecutionId, offer.Profile);
        using var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "executions"), offer.ExecutionId);
        if (!journal.Reserve(offer.SpecificationDigest, offer.Generation))
        {
            await ExecutionRecovery.ConfirmAsync(settings, core, offer.ExecutionId, offer.Generation, true, ct, offer.Profile);
            await RepositoryArtifacts.RecoverAsync(config, core, offer.ExecutionId, offer.Generation, ct);
            return;
        }
        using var mutations = new SemaphoreSlim(1, 1);
        var progress = new ExecutionProgress(journal, core, offer.ExecutionId, offer.Generation, mutations);
        using var models = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var pulsing = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Task? pulse = null;
        NodeLauncherConnection? launcher = null;
        var completed = false;
        bool Allowed()
        {
            var policy = NodeRepositoryPolicyLoader.Load(settings.RepositoryPolicyPath, settings.LauncherUserId);
            return policy.Allowed && policy.WorkspaceId == preparation.WorkspaceId && policy.Hash == preparation.PolicyHash;
        }
        try
        {
            if (!Allowed()) throw new IOException("Local preparation permission differs.");
            launcher = await NodeLauncherConnection.ConnectAsync(settings, ct, offer.Profile);
            await progress.AppendAsync(ExecutionStage.Starting, false, ct);
            var lifetime = offer.NotAfter - clock.GetUtcNow();
            var lease = new ExecutionLeaseWindow(clock, lifetime < TimeSpan.FromSeconds(60) ? lifetime : TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
            var pump = new ExecutionLeasePump(core, offer, progress, lease, Allowed, clock);
            var grant = await pump.RenewAsync(ct);
            await launcher.SendAsync(new(1, "start", offer.ExecutionId, offer.Generation, offer.Profile,
                offer.SpecificationDigest, offer.Instruction, LeaseMilliseconds: grant,
                Body: JsonSerializer.Serialize(new RepositoryLauncherBinding(preparation.WorkspaceId, preparation.SourceSha256, preparation.RuntimeSha256),
                    RepositoryPreparationJson.Default.RepositoryLauncherBinding)), ct);
            pulse = pump.RunAsync(launcher, models, pulsing.Token);
            using var receiving = CancellationTokenSource.CreateLinkedTokenSource(ct);
            receiving.CancelAfter(TimeSpan.FromSeconds(75));
            var calls = 0;
            while (true)
            {
                var message = await launcher.ReadAsync(receiving.Token);
                if (message.ExecutionId != offer.ExecutionId || message.Generation != offer.Generation) throw new IOException("Preparation identity differs.");
                switch (message.Kind)
                {
                    case "starting": break;
                    case "running": await progress.AppendAsync(ExecutionStage.Running, false, receiving.Token); break;
                    case "model-request":
                        if (message.CallId != ++calls || calls > 8 || message.Body is not { Length: > 0 and <= 131072 }
                            || JsonNode.Parse(message.Body) is not JsonObject body) throw new IOException("Preparation model request differs.");
                        LocalModelReply reply;
                        try { reply = await core.ModelAsync(offer.ExecutionId, new(offer.Generation, body), models.Token); }
                        catch (OperationCanceledException) when (models.IsCancellationRequested) { reply = new(409, "{}"); }
                        await launcher.SendAsync(new(1, "model-response", offer.ExecutionId, offer.Generation, offer.Profile,
                            CallId: message.CallId, StatusCode: reply.StatusCode, Body: reply.Body), receiving.Token);
                        break;
                    case "finished":
                    case "refused":
                        if (message.ProcessStopped != true) throw new IOException("Preparation stop is unconfirmed.");
                        ExecutionFailure.Record(logger, offer.ExecutionId, message);
                        pulsing.Cancel(); if (pulse is not null) await pulse;
                        await launcher.DisposeAsync(); launcher = null;
                        using (var finish = CancellationTokenSource.CreateLinkedTokenSource(ct))
                        {
                            finish.CancelAfter(TimeSpan.FromSeconds(15));
                            var captured = await RepositoryArtifacts.ReadAsync(config, offer.ExecutionId, offer.Generation, finish.Token);
                            var attached = captured is { } data && (await core.RepositoryArtifactAsync(offer.ExecutionId,
                                new(offer.Generation, data.Hash, data.Artifact), finish.Token)).ReceiptAttached;
                            var stage = message.State switch { "Succeeded" when attached && Allowed() => ExecutionStage.Succeeded,
                                "Failed" or "Refused" => ExecutionStage.Failed, "Cancelled" => ExecutionStage.Cancelled, _ => ExecutionStage.Unknown };
                            await progress.AppendAsync(stage, true, finish.Token);
                            if (stage == ExecutionStage.Succeeded && captured is { } retained)
                                await RepositoryArtifacts.AcknowledgeAsync(config, offer.ExecutionId, offer.Generation, retained.Hash, finish.Token);
                        }
                        completed = true; return;
                    default: throw new IOException("Unknown preparation progress.");
                }
            }
        }
        finally
        {
            models.Cancel(); pulsing.Cancel();
            try { if (pulse is not null) await pulse; }
            finally
            {
                if (launcher is not null) await launcher.DisposeAsync();
                if (!completed)
                {
                    using var recovery = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    await ExecutionRecovery.ConfirmAsync(settings, core, offer.ExecutionId, offer.Generation, true, recovery.Token, offer.Profile);
                    await RepositoryArtifacts.RecoverAsync(config, core, offer.ExecutionId, offer.Generation, recovery.Token);
                }
            }
        }
    }
}
