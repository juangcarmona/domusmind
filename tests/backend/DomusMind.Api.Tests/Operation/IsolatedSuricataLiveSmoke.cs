using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Joined native processes and real Core authority/accounting. The operator web login and resident OS users remain stand-ins.</summary>
[SupportedOSPlatform("linux")]
public sealed class IsolatedSuricataLiveSmoke(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [IsolatedLiveFact]
    public async Task Native_node_and_launcher_run_one_accounted_diagnosis_without_blocking_readings_and_recover_without_relaunch()
    {
        var endpoint = Required("DOMUSMIND_REAL_MODEL_ENDPOINT");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || !address.IsLoopback || address.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("An explicit loopback model endpoint is required.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(220));
        var ct = timeout.Token;
        await using var launcher = await NativeLauncherProcess.StartAsync(Required("DOMUSMIND_OPENCODE_BINARY"), Required("DOMUSMIND_NATIVE_EXECUTOR"), ct);
        var policy = Path.Combine(launcher.Root, "node-execution.json");
        await File.WriteAllTextAsync(policy, JsonSerializer.Serialize(new
        {
            version = 1, enabled = true, profile = NodeExecutionProtocol.Profile,
            engineVersion = NodeExecutionProtocol.EngineVersion, engineSha256 = NodeExecutionProtocol.EngineSha256
        }), ct);
        File.SetUnixFileMode(policy, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var upstream = new HeldLocalModel(new HttpClientHandler());
        var first = upstream.HoldNext();
        var ordinaryPoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var runtime = await SuricataRuntime.StartAsync(database,
            new("isolated-local-runtime", endpoint, [Required("DOMUSMIND_REAL_MODEL")], ApiKey: "not-needed"), upstream,
            new(policy, launcher.SocketPath, UnixPeerIdentity.CurrentUserId), Required("DOMUSMIND_NATIVE_NODE"), ordinaryPoll.Task);
        try
        {
            await runtime.WaitForExecutorAsync(ct);
            var unchanged = await IsolatedHostFingerprint.ReadAsync(ct);
            var positiveId = await runtime.SubmitIsolatedAsync("Describe brevemente las tres lecturas originales y sus límites, sin hacer cálculos ni operaciones adicionales.", ct);
            await first.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
            var pending = await runtime.ReadIsolatedAsync(positiveId, ct);
            pending.Execution!.State.Should().Be("Running");
            pending.Execution.ProcessStopped.Should().BeFalse();
            await IsolatedRuntimeEnvelope.AssertAsync(pending.Execution.Id);
            var beforeLease = pending.Execution.LeaseUntil;
            var reading = await runtime.QueueOrdinaryReadingAsync(ct);
            ordinaryPoll.TrySetResult();
            using (var readBound = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                readBound.CancelAfter(TimeSpan.FromSeconds(5));
                while (!await runtime.OrdinaryFinishedAsync(reading, readBound.Token)) await Task.Delay(50, readBound.Token);
            }
            await Task.Delay(TimeSpan.FromSeconds(4), ct);
            var renewed = await runtime.ReadIsolatedAsync(positiveId, ct);
            renewed.Execution!.LeaseUntil.Should().BeAfter(beforeLease!.Value);
            renewed.Execution.ProcessStopped.Should().BeFalse();
            first.Release.TrySetResult();
            var positive = await runtime.WaitForIsolatedAsync(positiveId, ct);
            positive.Status.Should().Be("completed", positive.OutcomeCode);
            positive.Execution!.State.Should().Be("Succeeded");
            positive.Execution.ProcessStopped.Should().BeTrue();
            positive.Execution.TargetNodeId.Should().Be(runtime.NodeId);
            positive.Execution.ExecutorNodeId.Should().Be(runtime.NodeId);
            positive.Execution.EngineVersion.Should().Be(NodeExecutionProtocol.EngineVersion);
            positive.Execution.Interpretation.Should().NotBeNullOrWhiteSpace();
            var facts = JsonSerializer.Deserialize(positive.Execution.EvidenceJson!, NodeExecutionJson.Default.NodeResultArray)!;
            facts.Should().HaveCount(3).And.OnlyContain(f => f.Status == NodeResultStatus.Succeeded
                && f.Source.StartsWith("node:" + runtime.NodeName + "/", StringComparison.Ordinal) && f.ObservedAt >= runtime.StartedAt);
            facts.Select(f => f.Source).Should().BeEquivalentTo(new[] { "memory", "load", "uptime" }
                .Select(capability => "node:" + runtime.NodeName + "/" + capability));
            facts.Should().OnlyContain(f => f.ObservedAt <= DateTimeOffset.UtcNow && f.Policy.Hash.Length == 64);
            (await runtime.EvidenceAsync(positiveId, ct)).ReadOnly.Should().BeTrue();
            (await IsolatedHostFingerprint.ReadAsync(ct)).Should().BeEquivalentTo(unchanged,
                "the isolated engine has only the evidence/relay mounts and cannot change host configuration or shared source");
            var calls = (await GatewayHost.ModelCallsAsync(database)).Where(r => Equals(r["item_id"], positiveId)).ToArray();
            calls.Length.Should().BeInRange(2, 4);
            calls.Should().OnlyContain(r => Equals(r["status"], "ok") && Equals(r["endpoint_kind"], "Local") && Equals(r["is_stub"], false));

            await runtime.WaitForExecutorAsync(ct);
            var cancellation = upstream.HoldNext();
            var cancelledId = await runtime.SubmitIsolatedAsync("Verificación sintética de cancelación durante una consulta.", ct);
            await cancellation.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
            await runtime.CancelIsolatedAsync(cancelledId, ct);
            var cancelled = await runtime.WaitForIsolatedAsync(cancelledId, ct);
            cancelled.Status.Should().Be("Cancelled");
            cancelled.Execution!.ProcessStopped.Should().BeTrue();
            cancelled.Execution.Interpretation.Should().BeNull();
            await IsolatedRuntimeEnvelope.AssertCancelledReceiptAsync(database, cancelledId, ct);

            await runtime.WaitForExecutorAsync(ct);
            var interruption = upstream.HoldNext();
            var interruptedId = await runtime.SubmitIsolatedAsync("Verificación sintética de recuperación tras una interrupción.", ct);
            await interruption.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
            var interrupted = await runtime.ReadIsolatedAsync(interruptedId, ct);
            var name = "domusmind-engine-" + interrupted.Execution!.Id.ToString("N");
            var before = await SnapshotAsync(name);
            await runtime.KillNodeAsync();
            runtime.RestartNode();
            var recovered = await runtime.WaitForIsolatedAsync(interruptedId, ct);
            recovered.Status.Should().Be("Unknown");
            recovered.Execution!.ProcessStopped.Should().BeTrue();
            recovered.Execution.Interpretation.Should().BeNull();
            await IsolatedRuntimeEnvelope.AssertCancelledReceiptAsync(database, interruptedId, ct);
            var after = await SnapshotAsync(name);
            after.Should().Be(before, "recovery cannot start or replace the original container");
            (await NativeLauncherProcess.DockerAsync(["inspect", "--format", "{{.State.Running}}|{{.State.Pid}}", name])).Trim().Should().Be("false|0");
            await runtime.WaitForExecutorAsync(ct);
            if (Environment.GetEnvironmentVariable("DOMUSMIND_SURICATA_EVIDENCE") is { Length: > 0 } evidence)
            {
                await using var output = new FileStream(evidence, new FileStreamOptions
                { Mode = FileMode.CreateNew, Access = FileAccess.Write, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite });
                await JsonSerializer.SerializeAsync(output, new { observedAt = DateTimeOffset.UtcNow, runtime.NodeId, runtime.NodeName,
                    positiveId, cancelledId, interruptedId, calls = calls.Length,
                    tokens = calls.Sum(r => Convert.ToInt32(r["prompt_tokens"]) + Convert.ToInt32(r["completion_tokens"])),
                    nativeNode = true, nodeMutualTls = true, ordinaryReadingResponsive = true, leaseRenewedDuringHeldCall = true,
                    rootCancellationStopped = true, interruptedUnknownStopped = true, containerUnchangedAcrossRestart = true,
                    inspectedFixedEnvelope = true, cancelledAttemptReceipts = 2,
                    residentAccountsQualified = false, ownerWebLoginQualified = false }, cancellationToken: ct);
            }
        }
        catch
        {
            ordinaryPoll.TrySetResult();
            first.Release.TrySetResult();
            throw;
        }
    }

    private static Task<string> SnapshotAsync(string name) => NativeLauncherProcess.DockerAsync(
        ["inspect", "--format", "{{.Id}}|{{.State.StartedAt}}|{{.RestartCount}}", name]);
    private static string Required(string key) => Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException(key + " is required.");
    private sealed class IsolatedLiveFactAttribute : FactAttribute
    {
        public IsolatedLiveFactAttribute()
        {
            if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("DOMUSMIND_SURICATA_ISOLATED_LIVE") != "1")
                Skip = "Opt in to the joined native node/launcher/local-model qualification.";
        }
    }
}
