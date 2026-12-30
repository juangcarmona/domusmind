using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Actual native programs, Core accounting and a disposable curated export. Resident root users and owner login remain stand-ins.</summary>
[SupportedOSPlatform("linux")]
public sealed class RepositoryPreparationLiveSmoke(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [PreparationLiveFact]
    public async Task Confirmed_preparation_captures_actual_OpenCode_changes_and_fixed_tests_without_applying_them()
    {
        var endpoint = Required("DOMUSMIND_REAL_MODEL_ENDPOINT");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || !address.IsLoopback || address.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("An explicit loopback model endpoint is required.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(240));
        var ct = timeout.Token;
        const string recipe = "import test from 'node:test'; import assert from 'node:assert/strict'; import {value} from '/workspace/example.mjs'; test('prepared value',()=>assert.equal(value,2));";
        var source = new RepositorySourceSnapshot(1, Guid.NewGuid(), "juangcarmona/domusmind", 1176806574, new string('a', 40), "node-test-v1",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipe))), ["example.mjs"], [new("example.mjs", "export const value = 1;\n")]);
        await using var launcher = await NativeLauncherProcess.StartAsync(Required("DOMUSMIND_OPENCODE_BINARY"), Required("DOMUSMIND_NATIVE_EXECUTOR"), ct, source, recipe);
        var diagnosisPolicy = Path.Combine(launcher.Root, "diagnosis-policy.json");
        var repositoryPolicy = Path.Combine(launcher.Root, "repository-policy.json");
        await File.WriteAllTextAsync(diagnosisPolicy, JsonSerializer.Serialize(new { version = 1, enabled = true, profile = NodeExecutionProtocol.Profile,
            engineVersion = NodeExecutionProtocol.EngineVersion, engineSha256 = NodeExecutionProtocol.EngineSha256 }), ct);
        await File.WriteAllTextAsync(repositoryPolicy, JsonSerializer.Serialize(new { version = 1, enabled = true, profile = RepositoryPreparationProtocol.Profile,
            workspaceId = source.WorkspaceId, engineVersion = NodeExecutionProtocol.EngineVersion, engineSha256 = NodeExecutionProtocol.EngineSha256 }), ct);
        foreach (var path in new[] { diagnosisPolicy, repositoryPolicy }) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var upstream = new HeldLocalModel(new HttpClientHandler());
        var positiveHold = upstream.HoldNext();
        var ordinaryPoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var runtime = await SuricataRuntime.StartAsync(database,
            new("preparation-local-runtime", endpoint, [Required("DOMUSMIND_REAL_MODEL")], ApiKey: "not-needed"), upstream,
            new(diagnosisPolicy, launcher.SocketPath, UnixPeerIdentity.CurrentUserId, repositoryPolicy), Required("DOMUSMIND_NATIVE_NODE"), ordinaryPoll.Task);
        try
        {
            await runtime.WaitForPreparationAsync(ct);
            var proposed = await runtime.ProposePreparationAsync("Change /workspace/example.mjs so its exported value equals 2 instead of 1. Read the file, edit only that file, then briefly describe the change. Do not run shell commands or tests.", Guid.NewGuid(), ct);
            proposed.Confirmed.Should().BeFalse();
            proposed.Scope.SourceSha256.Should().Be(RepositorySnapshot.Digest(source));
            (await runtime.ReadPreparationAsync(proposed.Id, ct)).ExecutionId.Should().BeNull();
            var accepted = await runtime.ConfirmPreparationAsync(proposed, ct);
            (await runtime.ConfirmPreparationAsync(proposed, ct)).Should().Be(accepted);
            await positiveHold.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
            var running = await runtime.ReadPreparationAsync(proposed.Id, ct);
            running.Status.Should().Be("Running");
            await RepositoryRuntimeEnvelope.AssertAsync(running.ExecutionId!.Value);
            var reading = await runtime.QueueOrdinaryReadingAsync(ct);
            ordinaryPoll.TrySetResult();
            using (var readBound = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                readBound.CancelAfter(TimeSpan.FromSeconds(5));
                while (!await runtime.OrdinaryFinishedAsync(reading, readBound.Token)) await Task.Delay(50, readBound.Token);
            }
            positiveHold.Release.TrySetResult();
            var turn = await runtime.WaitForPreparedAsync(proposed.Id, ct);
            Console.WriteLine("Preparation outcome: " + turn.Status + "; stopped=" + turn.ProcessStopped + "; captured=" + (turn.Review is not null));
            turn.Status.Should().Be("Succeeded"); turn.ProcessStopped.Should().BeTrue();
            turn.Review.Should().NotBeNull();
            turn.Review!.Changes.Should().ContainSingle(c => c.Path == "example.mjs" && c.Kind == "modified" && c.Before == "export const value = 1;\n" && c.After!.Contains("2"));
            turn.Review.TestOutcome.Should().Be("exited"); turn.Review.TestExitCode.Should().Be(0);
            turn.Review.TestCommand.Should().Be(RepositoryPreparationProtocol.TestCommand);
            var calls = (await GatewayHost.ModelCallsAsync(database)).Where(r => Equals(r["item_id"], accepted.RootWorkId)).ToArray();
            calls.Length.Should().BeInRange(2, 8);
            calls.Should().OnlyContain(r => Equals(r["status"], "ok") && Equals(r["endpoint_kind"], "Local") && Equals(r["is_stub"], false));
            await RepositoryRuntimeEnvelope.WaitForReleasedAsync(turn.ExecutionId!.Value, ct);
            var saved = JsonSerializer.Deserialize(await File.ReadAllBytesAsync(Path.Combine(launcher.Root, "source.json"), ct), RepositoryPreparationJson.Default.RepositorySourceSnapshot)!;
            saved.Files.Single().Content.Should().Be("export const value = 1;\n", "preparation never applies to the enrolled source");

            await runtime.WaitForPreparationAsync(ct);
            var cancellation = upstream.HoldNext();
            var cancelPreview = await runtime.ProposePreparationAsync("Prepare the same bounded value change; synthetic cancellation qualification.", Guid.NewGuid(), ct);
            var cancelRoot = await runtime.ConfirmPreparationAsync(cancelPreview, ct);
            await cancellation.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
            await runtime.CancelPreparationAsync(cancelPreview.Id, ct);
            var cancelled = await runtime.WaitForPreparedAsync(cancelPreview.Id, ct);
            cancelled.Status.Should().Be("Cancelled"); cancelled.ProcessStopped.Should().BeTrue();
            await IsolatedRuntimeEnvelope.AssertCancelledReceiptAsync(database, cancelRoot.RootWorkId, ct);

            await runtime.WaitForPreparationAsync(ct);
            var interruption = upstream.HoldNext();
            var interruptedPreview = await runtime.ProposePreparationAsync("Prepare the same bounded value change; synthetic node recovery qualification.", Guid.NewGuid(), ct);
            var interruptedRoot = await runtime.ConfirmPreparationAsync(interruptedPreview, ct);
            await interruption.Arrived.Task.WaitAsync(TimeSpan.FromSeconds(25), ct);
            var interrupted = await runtime.ReadPreparationAsync(interruptedPreview.Id, ct);
            var interruptedId = interrupted.ExecutionId!.Value;
            var before = await RepositoryRuntimeEnvelope.SnapshotAsync(interruptedId);
            await runtime.KillNodeAsync(); runtime.RestartNode();
            var recovered = await runtime.WaitForPreparedAsync(interruptedPreview.Id, ct);
            recovered.Status.Should().Be("Unknown"); recovered.ProcessStopped.Should().BeTrue();
            (await RepositoryRuntimeEnvelope.SnapshotAsync(interruptedId)).Should().Be(before, "recovery cannot start another CLI process");
            while (recovered.Review is null)
            {
                await Task.Delay(100, ct); recovered = await runtime.ReadPreparationAsync(interruptedPreview.Id, ct);
            }
            recovered.Review.TestOutcome.Should().Be("not-run", "recovery cannot run a test recipe");
            await IsolatedRuntimeEnvelope.AssertCancelledReceiptAsync(database, interruptedRoot.RootWorkId, ct);
            var proof = Environment.GetEnvironmentVariable("DOMUSMIND_PREPARATION_EVIDENCE");
            if (proof is not null)
            {
                await File.WriteAllTextAsync(proof, JsonSerializer.Serialize(new { status = turn.Status, turn.ProcessStopped,
                    turn.ExecutionId, artifact = turn.Review.ArtifactSha256, calls = calls.Length, turn.Review.TestCommand,
                    turn.Review.TestExitCode, turn.Review.TestStartedAt, turn.Review.TestFinishedAt,
                    cancelled = cancelled.Status, recovered = recovered.Status, recoveredStopped = recovered.ProcessStopped, noRelaunch = true,
                    recoveredTest = recovered.Review.TestOutcome }), ct);
                File.SetUnixFileMode(proof, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        finally { Console.WriteLine("Native preparation metadata: " + runtime.NativeNodeMetadata); }
    }
    private static string Required(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : throw new InvalidOperationException(name + " is required.");
    private sealed class PreparationLiveFactAttribute : FactAttribute
    {
        public PreparationLiveFactAttribute() { if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("DOMUSMIND_PREPARATION_LIVE") != "1") Skip = "Opt in to actual native preparation with the explicit local model."; }
    }
}
