using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class PreparationWorkspaceLossTests
{
    [RepositoryCustodyFact]
    public Task Interrupted_preparation_recovers_available_changes_without_rerunning_or_applying() => RunAsync(destroyWorkspace: false);

    [RepositoryCustodyFact]
    public Task Changes_destroyed_before_capture_are_explicitly_unavailable_and_the_execution_stays_unknown() => RunAsync(destroyWorkspace: true);

    private static async Task RunAsync(bool destroyWorkspace)
    {
        var id = Guid.NewGuid();
        var root = Path.Combine("/tmp", "dm699-loss-" + id.ToString("N"));
        ExecutionDirectory.EnsurePrivate(root);
        var writer = "domusmind-699-loss-writer-" + id.ToString("N");
        const string recipe = "import assert from 'node:assert/strict'; assert.equal(1,1);\n";
        var source = RepositorySnapshotTests.Source() with { TestRecipeSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipe))) };
        var sourcePath = Path.Combine(root, "source.json"); var recipePath = Path.Combine(root, "recipe.mjs");
        await File.WriteAllBytesAsync(sourcePath, JsonSerializer.SerializeToUtf8Bytes(source, RepositoryPreparationJson.Default.RepositorySourceSnapshot));
        await File.WriteAllTextAsync(recipePath, recipe);
        foreach (var path in new[] { sourcePath, recipePath }) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var config = new LauncherConfiguration(1, true, UnixPeerIdentity.CurrentUserId, Path.Combine(root, "control.sock"), root,
            "/unused/engine", "/unused/worker", new string('a', 64), Environment.GetEnvironmentVariable("DOMUSMIND_CAPACITY_REPORT") ?? "/run/storage-capacity.json",
            Environment.GetEnvironmentVariable("DOMUSMIND_STORAGE_GUARD") ?? "/usr/local/libexec/storage-guard",
            new(1, true, source.WorkspaceId, Guid.NewGuid(), sourcePath, recipePath));
        var stage = FixedContainerPlan.DirectoryPath(config, id); ExecutionDirectory.EnsurePrivate(stage);
        await File.WriteAllBytesAsync(Path.Combine(stage, "preparation.json"), JsonSerializer.SerializeToUtf8Bytes(
            new RepositoryWorkerInput("Synthetic interrupted preparation", source, id), RepositoryPreparationJson.Default.RepositoryWorkerInput));
        using (var journal = ExecutionJournal.Open(Path.Combine(root, "journal"), id))
        { journal.Reserve(new string('b', 64), 1); journal.Append(1, ExecutionStage.Running, DateTimeOffset.UtcNow, false); }
        var original = await File.ReadAllBytesAsync(sourcePath);
        try
        {
            foreach (var mode in new[] { "admit", "containers" })
                (await LauncherCommand.RunAsync(config.StorageGuard, [mode], root, TimeSpan.FromSeconds(5), default)).ExitCode.Should().Be(0);
            await CommandAsync(root, WorkspaceCustodyPlan.CreateVolume(id));
            await CommandAsync(root, WorkspaceCustodyPlan.CreateCustodian(id));
            await DockerAsync(root, "start", WorkspaceCustodyPlan.Custodian(id));
            var script = "const f=require('fs');const source=" + JsonSerializer.Serialize(source.Files)
                + ";for(const v of source){f.mkdirSync(require('path').dirname('/workspace/'+v.Path),{recursive:true});f.writeFileSync('/workspace/'+v.Path,v.Content);}"
                + "f.writeFileSync('/workspace/src/example.js','changed\\n');"
                + "f.writeFileSync('/workspace/.domusmind-preparation','" + id.ToString("N") + "|" + RepositorySnapshot.Digest(source) + "');";
            await DockerAsync(root, "run", "--pull", "never", "--name", writer, "--label", "codex.task=node-missing-behaviours",
                "--label", "domusmind.execution=" + id.ToString("N"), "--network", "none", "--read-only", "--user", "10000:10000",
                "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--cpus", "0.5", "--memory", "134217728",
                "--memory-swap", "134217728", "--pids-limit", "32", "--log-driver", "none", "--mount", WorkspaceCustodyPlan.Mount(id),
                RepositoryPreparationProtocol.RuntimeImage, "node", "-e", script);
            File.Exists(Path.Combine(stage, "artifact.json")).Should().BeFalse("the actual workspace change has not been captured durably");
            if (destroyWorkspace)
            {
                // Deliberate loss of this owned disposable fixture models volatile-volume loss, not production collection.
                await RemoveContainerAsync(root, writer, id);
                await RemoveContainerAsync(root, WorkspaceCustodyPlan.Custodian(id), id);
                await RemoveVolumeAsync(root, id);
            }
            var recovered = await MessageAsync(config, new(1, "recover", id, 1, RepositoryPreparationProtocol.Profile));
            recovered.Kind.Should().Be("recovered"); recovered.State.Should().Be("Unknown"); recovered.ProcessStopped.Should().BeTrue();
            if (destroyWorkspace)
            {
                recovered.Body.Should().BeNull();
                (await MessageAsync(config, new(1, "artifact", id, 1, RepositoryPreparationProtocol.Profile))).Kind.Should().Be("artifact-unavailable");
                File.Exists(Path.Combine(stage, "artifact.json")).Should().BeFalse();
            }
            else
            {
                recovered.Body.Should().HaveLength(64);
                var bytes = await File.ReadAllBytesAsync(Path.Combine(stage, "artifact.json"));
                var captured = JsonSerializer.Deserialize(bytes, RepositoryPreparationJson.Default.RepositoryPreparationArtifact)!;
                captured.ExecutionId.Should().Be(id);
                captured.Changes.Should().ContainSingle().Which.After.Should().Be("changed\n");
                captured.Test.Outcome.Should().Be("not-run");
                recovered.Body.Should().Be(RepositoryArtifact.Digest(captured));
                (await MessageAsync(config, new(1, "recover", id, 1, RepositoryPreparationProtocol.Profile))).Body.Should().Be(recovered.Body);
                (await File.ReadAllBytesAsync(Path.Combine(stage, "artifact.json"))).Should().Equal(bytes);
            }
            var installation = RepositoryInstallation.Load(config)!;
            var replay = await MessageAsync(config, new(1, "start", id, 1, RepositoryPreparationProtocol.Profile, new string('b', 64),
                "Do not repeat this preparation", LeaseMilliseconds: 15000,
                Body: JsonSerializer.Serialize(new RepositoryLauncherBinding(source.WorkspaceId, installation.SourceSha256, installation.RuntimeSha256),
                    RepositoryPreparationJson.Default.RepositoryLauncherBinding)));
            replay.State.Should().Be("Unknown"); replay.ProcessStopped.Should().BeTrue();
            foreach (var name in new[] { FixedContainerPlan.Name(id), RepositoryContainerPlan.TestName(id) })
                (await DockerAsync(root, "container", "ls", "--all", "--filter", "name=^/" + name + "$", "--format", "{{.ID}}")).Should().BeNullOrWhiteSpace();
            (await File.ReadAllBytesAsync(sourcePath)).Should().Equal(original);
            using var retained = ExecutionJournal.Open(Path.Combine(root, "journal"), id);
            retained.Reserve(new string('b', 64), 1).Should().BeFalse();
            retained.ReadIntent()!.SpecificationDigest.Should().Be(new string('b', 64));
        }
        finally
        {
            await RemoveContainerAsync(root, writer, id);
            await RemoveContainerAsync(root, WorkspaceCustodyPlan.Custodian(id), id);
            await RemoveVolumeAsync(root, id);
            Directory.Delete(root, true);
        }
    }

    private static async Task<LocalExecutionMessage> MessageAsync(LauncherConfiguration config, LocalExecutionMessage message)
    {
        using var buffer = new MemoryStream(); await using var channel = new ExecutionChannel(buffer);
        await RepositoryLauncher.HandleAsync(config, channel, message, default);
        buffer.Position = 0;
        return JsonSerializer.Deserialize((await channel.ReadAsync(default))!, LocalExecutionJson.Default.LocalExecutionMessage)!;
    }
    private static async Task<string> CommandAsync(string root, string[] arguments)
    {
        var result = await LauncherCommand.RunAsync("/usr/bin/docker", arguments, root, TimeSpan.FromSeconds(10), default);
        result.ExitCode.Should().Be(0, result.Error); return result.Output;
    }
    private static Task<string> DockerAsync(string root, params string[] arguments) => CommandAsync(root, [FixedContainerPlan.DockerHost, .. arguments]);
    private static async Task RemoveContainerAsync(string root, string name, Guid id)
    {
        if (string.IsNullOrWhiteSpace(await DockerAsync(root, "container", "ls", "--all", "--filter", "name=^/" + name + "$", "--format", "{{.ID}}"))) return;
        (await DockerAsync(root, "inspect", "--format", "{{index .Config.Labels \"domusmind.execution\"}}|{{.Image}}", name)).Trim()
            .Should().Be(id.ToString("N") + "|" + RepositoryPreparationProtocol.RuntimeImage);
        await DockerAsync(root, "stop", "--time", "2", name); await DockerAsync(root, "rm", name);
    }
    private static async Task RemoveVolumeAsync(string root, Guid id)
    {
        var volume = WorkspaceCustodyPlan.Volume(id);
        if (string.IsNullOrWhiteSpace(await DockerAsync(root, "volume", "ls", "--filter", "name=^" + volume + "$", "--format", "{{.Name}}"))) return;
        (await DockerAsync(root, "volume", "inspect", "--format", "{{index .Labels \"domusmind.execution\"}}", volume)).Trim().Should().Be(id.ToString("N"));
        (await DockerAsync(root, "container", "ls", "--all", "--filter", "volume=" + volume, "--format", "{{.ID}}")).Should().BeNullOrWhiteSpace();
        await DockerAsync(root, "volume", "rm", volume);
    }
}
