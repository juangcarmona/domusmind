using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Nodes;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using Microsoft.Extensions.Logging;
using DomusMind.Node.Readers;

namespace DomusMind.Node.Polling;

/// <summary>One claimed execution, with original local facts and no relaunch path.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ExecutionAttempt(NodeConfig config, ExecutionCoreClient core, ReadingRunner readers, TimeProvider clock, ILogger logger)
{
    internal async Task RunAsync(NodeExecutionOffer offer, CancellationToken ct)
    {
        var settings = config.Execution ?? throw new InvalidOperationException("Execution is not configured.");
        if (!Valid(offer, clock.GetUtcNow())) throw new IOException("Execution offer is invalid or expired.");
        ExecutionProfile.Record(config.StateDirectory, offer.ExecutionId, offer.Profile);
        using var journal = ExecutionJournal.Open(Path.Combine(config.StateDirectory, "executions"), offer.ExecutionId);
        if (!journal.Reserve(offer.SpecificationDigest, offer.Generation))
        {
            await ExecutionRecovery.ConfirmAsync(settings, core, offer.ExecutionId, offer.Generation, reportToCore: true, ct);
            return;
        }
        using var mutations = new SemaphoreSlim(1, 1);
        var progress = new ExecutionProgress(journal, core, offer.ExecutionId, offer.Generation, mutations);
        using var models = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var pulsing = CancellationTokenSource.CreateLinkedTokenSource(ct);
        Task? pulse = null;
        NodeLauncherConnection? launcher = null;
        var completed = false;
        try
        {
            var policy = PolicyLoader.Load(config.PolicyPath);
            var executionPolicy = NodeExecutionPolicyLoader.Load(settings.PolicyPath, policy, settings.LauncherUserId);
            if (!executionPolicy.Allowed) throw new IOException("Local execution permission is unavailable.");
            bool Allowed()
            {
                var now = PolicyLoader.Load(config.PolicyPath);
                var execution = NodeExecutionPolicyLoader.Load(settings.PolicyPath, now, settings.LauncherUserId);
                return now.Info.Hash == policy.Info.Hash && execution.Allowed && execution.Hash == executionPolicy.Hash;
            }
            var evidence = new List<NodeResult>();
            foreach (var capability in new[] { NodeCatalogue.Memory, NodeCatalogue.Load, NodeCatalogue.Uptime })
            {
                var id = $"{offer.ExecutionId:N}:{capability}";
                var reading = await readers.ReadAsync(new(id, id, capability, []), policy, ct);
                if (reading.Status != NodeResultStatus.Succeeded) throw new IOException("An original reading is unavailable.");
                evidence.Add(reading);
            }
            var facts = evidence.ToArray();
            await ExecutionArtifacts.WriteAsync(config.StateDirectory, offer.ExecutionId, false,
                JsonSerializer.SerializeToUtf8Bytes(new NodeEvidenceBundle(offer.Instruction, facts), LocalExecutionJson.Default.NodeEvidenceBundle), ct);
            launcher = await NodeLauncherConnection.ConnectAsync(settings, ct);
            using (var starting = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                starting.CancelAfter(TimeSpan.FromSeconds(3));
                await progress.AppendAsync(ExecutionStage.Starting, false, starting.Token);
            }
            var lifetime = offer.NotAfter - clock.GetUtcNow();
            if (lifetime <= TimeSpan.Zero) throw new IOException("Execution deadline ended before launch.");
            var lease = new ExecutionLeaseWindow(clock, lifetime < TimeSpan.FromSeconds(60) ? lifetime : TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(15));
            var pump = new ExecutionLeasePump(core, offer, progress, lease, Allowed, clock);
            var grant = await pump.RenewAsync(ct);
            await launcher.SendAsync(new(NodeExecutionProtocol.Version, "start", offer.ExecutionId, offer.Generation,
                NodeExecutionProtocol.Profile, offer.SpecificationDigest, offer.Instruction, facts, grant), ct);
            pulse = pump.RunAsync(launcher, models, pulsing.Token);
            using var receiving = CancellationTokenSource.CreateLinkedTokenSource(ct);
            receiving.CancelAfter(TimeSpan.FromSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds + 15));
            var modelCalls = 0;
            while (true)
            {
                var message = await launcher.ReadAsync(receiving.Token);
                if (message.ExecutionId != offer.ExecutionId || message.Generation != offer.Generation) throw new IOException("Execution identity differs.");
                switch (message.Kind)
                {
                    case "starting": break;
                    case "running":
                        using (var running = CancellationTokenSource.CreateLinkedTokenSource(ct))
                        {
                            running.CancelAfter(TimeSpan.FromSeconds(3));
                            await progress.AppendAsync(ExecutionStage.Running, false, running.Token);
                        }
                        break;
                    case "model-request":
                        if (message.CallId != ++modelCalls || modelCalls > 4) throw new IOException("Model call sequence or capacity differs.");
                        await ModelAsync(launcher, offer, message, models.Token, ct);
                        break;
                    case "finished":
                    case "refused":
                        if (message.ProcessStopped != true) throw new IOException("Execution stop remains unconfirmed.");
                        await FinishAsync(offer, message, facts, progress, Allowed, ct);
                        completed = true;
                        return;
                    default: throw new IOException("Unsupported launcher progress.");
                }
            }
        }
        finally
        {
            models.Cancel();
            pulsing.Cancel();
            try { if (pulse is not null) await pulse; }
            finally
            {
                try { if (launcher is not null) await launcher.DisposeAsync(); }
                finally
                {
                    if (!completed)
                    {
                        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                        await ExecutionRecovery.ConfirmAsync(settings, core, offer.ExecutionId, offer.Generation, reportToCore: true, cleanup.Token);
                    }
                }
            }
        }
    }

    private async Task ModelAsync(NodeLauncherConnection launcher, NodeExecutionOffer offer, LocalExecutionMessage message,
        CancellationToken modelToken, CancellationToken transport)
    {
        if (message.CallId is not (>= 1 and <= 4) || message.Body is not { Length: > 0 and <= 131072 }
            || JsonNode.Parse(message.Body) is not JsonObject body) throw new IOException("Execution model request is invalid.");
        LocalModelReply reply;
        try { reply = await core.ModelAsync(offer.ExecutionId, new(offer.Generation, body), modelToken); }
        catch (OperationCanceledException) when (modelToken.IsCancellationRequested) { reply = new(409, "{}"); }
        await launcher.SendAsync(new(NodeExecutionProtocol.Version, "model-response", offer.ExecutionId, offer.Generation,
            offer.Profile, CallId: message.CallId, StatusCode: reply.StatusCode, Body: reply.Body), transport);
    }

    private async Task FinishAsync(NodeExecutionOffer offer, LocalExecutionMessage message, NodeResult[] evidence,
        ExecutionProgress progress, Func<bool> locallyAllowed, CancellationToken ct)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(5));
        ExecutionFailure.Record(logger, offer.ExecutionId, message);
        var stage = message.State switch
        {
            "Succeeded" => ExecutionStage.Succeeded, "Failed" => ExecutionStage.Failed, "Refused" => ExecutionStage.Refused,
            "Cancelled" => ExecutionStage.Cancelled, _ => ExecutionStage.Unknown
        };
        if (stage == ExecutionStage.Succeeded)
        {
            if (!locallyAllowed()) throw new IOException("Local execution permission changed before publication.");
            var result = message.Body is null ? null : JsonSerializer.Deserialize(message.Body, LocalExecutionJson.Default.LocalEngineResult);
            if (result is not { Succeeded: true, Interpretation.Length: > 0 and <= NodeExecutionProtocol.MaximumInterpretationCharacters })
                throw new IOException("Final execution artifact is invalid.");
            var artifact = new NodeExecutionArtifact(offer.Generation, evidence, result.Interpretation);
            await ExecutionArtifacts.WriteAsync(config.StateDirectory, offer.ExecutionId, true,
                JsonSerializer.SerializeToUtf8Bytes(artifact, NodeExecutionJson.Default.NodeExecutionArtifact), bound.Token);
            await progress.Mutations.WaitAsync(bound.Token);
            try { await core.ArtifactAsync(offer.ExecutionId, artifact, bound.Token); }
            finally { progress.Mutations.Release(); }
        }
        await progress.AppendAsync(stage, true, bound.Token);
    }

    internal static bool Valid(NodeExecutionOffer offer, DateTimeOffset now) => offer.ExecutionId != Guid.Empty && offer.Generation > 0
        && offer.TargetNodeId != Guid.Empty && offer.Profile == NodeExecutionProtocol.Profile && offer.EngineVersion == NodeExecutionProtocol.EngineVersion
        && offer.SpecificationDigest is { Length: 64 } digest && digest.All(char.IsAsciiHexDigit)
        && offer.Instruction is { Length: > 0 and <= NodeExecutionProtocol.MaximumInstructionCharacters }
        && offer.NotAfter > now && offer.LeaseUntil > now && offer.LeaseUntil <= offer.NotAfter;
}
