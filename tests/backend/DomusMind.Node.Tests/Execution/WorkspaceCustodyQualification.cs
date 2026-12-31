using System.Security.Cryptography;
using System.Text;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class RepositoryCustodyFactAttribute : FactAttribute
{
    public RepositoryCustodyFactAttribute()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("DOMUSMIND_REPOSITORY_CUSTODY_LIVE") != "1")
            Skip = "Opt in to the bounded Docker workspace custody qualification.";
    }
}

[SupportedOSPlatform("linux")]
public sealed class WorkspaceCustodyQualification
{
    [RepositoryCustodyFact]
    public async Task Kernel_bounds_and_custody_preserve_source_after_writer_exit_until_immutable_capture()
    {
        var id = Guid.NewGuid();
        var home = Path.Combine("/tmp", "dm661-custody-" + id.ToString("N"));
        ExecutionDirectory.EnsurePrivate(home);
        var writer = "domusmind-661-writer-" + id.ToString("N");
        var volume = WorkspaceCustodyPlan.Volume(id);
        var keeper = WorkspaceCustodyPlan.Custodian(id);
        var config = new LauncherConfiguration(1, true, UnixPeerIdentity.CurrentUserId, Path.Combine(home, "launcher.sock"), home,
            "/unused/engine", "/unused/worker", new string('a', 64), "/unused/capacity", "/unused/guard");
        const string recipe = "import test from 'node:test'; import assert from 'node:assert/strict'; import fs from 'node:fs'; test('actual source',()=>assert.equal(fs.readFileSync('/workspace/src/example.js','utf8'),'changed\\n'));";
        var source = RepositorySnapshotTests.Source() with { TestRecipeSha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipe))) };
        var stage = FixedContainerPlan.DirectoryPath(config, id);
        ExecutionDirectory.EnsurePrivate(stage);
        await File.WriteAllTextAsync(Path.Combine(stage, "tests.mjs"), recipe);
        File.SetUnixFileMode(Path.Combine(stage, "tests.mjs"), UnixFileMode.UserRead | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        try
        {
            foreach (var mode in new[] { "admit", "containers" })
                (await LauncherCommand.RunAsync(Environment.GetEnvironmentVariable("DOMUSMIND_STORAGE_GUARD") ?? "/usr/local/libexec/storage-guard", [mode], home, TimeSpan.FromSeconds(5), default)).ExitCode.Should().Be(0);
            (await Command(WorkspaceCustodyPlan.CreateVolume(id))).ExitCode.Should().Be(0);
            (await Command(WorkspaceCustodyPlan.CreateCustodian(id))).ExitCode.Should().Be(0);
            (await Docker("start", keeper)).ExitCode.Should().Be(0);
            var script = "const f=require('fs'); f.mkdirSync('/workspace/src'); f.writeFileSync('/workspace/src/example.js','changed\\n');"
                + "f.writeFileSync('/workspace/.domusmind-preparation','" + id.ToString("N") + "|" + RepositorySnapshot.Digest(source) + "');"
                + "let bytes=false,inodes=false,n=0; try{f.writeFileSync('/workspace/fill',Buffer.alloc(9*1024*1024))}catch(e){if(e.code!=='ENOSPC')throw e;bytes=true}"
                + "const length=f.statSync('/workspace/fill').size; f.unlinkSync('/workspace/fill'); f.mkdirSync('/workspace/inodes');"
                + "try{for(;n<512;n++)f.writeFileSync('/workspace/inodes/f'+n,'')}catch(e){if(e.code!=='ENOSPC')throw e;inodes=true}"
                + "f.rmSync('/workspace/inodes',{recursive:true}); console.log(JSON.stringify({bytes,inodes,length,n}));";
            var written = await Docker("run", "--pull", "never", "--name", writer, "--label", "codex.task=domusmind-661-custody",
                "--label", "domusmind.execution=" + id.ToString("N"), "--network", "none", "--read-only", "--user", "10000:10000",
                "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--memory", "134217728", "--memory-swap", "134217728",
                "--cpus", "0.5", "--pids-limit", "32", "--log-driver", "none", "--mount", WorkspaceCustodyPlan.Mount(id),
                RepositoryPreparationProtocol.RuntimeImage, "node", "-e", script);
            written.ExitCode.Should().Be(0);
            using var limits = JsonDocument.Parse(written.Output);
            limits.RootElement.GetProperty("bytes").GetBoolean().Should().BeTrue();
            limits.RootElement.GetProperty("inodes").GetBoolean().Should().BeTrue();
            limits.RootElement.GetProperty("length").GetInt64().Should().BeLessThanOrEqualTo(RepositoryPreparationProtocol.WorkspaceBytes);
            limits.RootElement.GetProperty("n").GetInt32().Should().BeLessThan(RepositoryPreparationProtocol.WorkspaceInodes);
            (await Docker("inspect", "--format", "{{.State.Running}}", writer)).Output.Trim().Should().Be("false");
            (await Docker("inspect", "--format", "{{.State.Running}}", keeper)).Output.Trim().Should().Be("true");
            var retained = await Docker("exec", keeper, "node", "-e", "process.stdout.write(require('fs').readFileSync('/workspace/src/example.js'))");
            retained.Output.Should().Be("changed\n");
            var readonlyMount = await Docker("exec", keeper, "node", "-e",
                "try{require('fs').writeFileSync('/workspace/forbidden','bad');process.exit(2)}catch(e){if(e.code!=='EROFS')throw e}");
            readonlyMount.ExitCode.Should().Be(0);
            var actual = await RepositoryCapture.ReadAsync(config, id, source, default);
            var test = await RepositoryTestRunner.RunAsync(config, id, source.TestRecipeSha256, default);
            test.Outcome.Should().Be("exited");
            test.ExitCode.Should().Be(0);
            test.Command.Should().Be(RepositoryPreparationProtocol.TestCommand);
            var observed = await Docker("inspect", "--format", "{{.Id}}|{{.State.StartedAt}}", RepositoryContainerPlan.TestName(id));
            (await RepositoryTestRunner.RunAsync(config, id, source.TestRecipeSha256, default)).Should().Be(test);
            (await Docker("inspect", "--format", "{{.Id}}|{{.State.StartedAt}}", RepositoryContainerPlan.TestName(id))).Output.Should().Be(observed.Output);
            var artifact = RepositoryArtifact.Capture(id, source, RepositorySnapshot.Digest(source), actual, test, "Unverified CLI claim");
            artifact.Changes.Should().Contain(c => c.Path == "src/example.js" && c.After == "changed\n");
            (await RepositoryCapture.RetainAsync(config, artifact, default)).Should().Be(RepositoryArtifact.Digest(artifact));
            RepositoryArtifact.Digest(artifact).Should().HaveLength(64);
            await FluentActions.Awaiting(() => RepositoryCleanup.ReleaseAsync(config, id, new string('0', 64), default))
                .Should().ThrowAsync<IOException>();
            await FluentActions.Awaiting(() => RepositoryCleanup.ReleaseAsync(config, id, RepositoryArtifact.Digest(artifact), default))
                .Should().ThrowAsync<IOException>("the stopped writer is still a dependent container");
            (await Docker("inspect", "--format", "{{index .Config.Labels \"domusmind.execution\"}}", writer)).Output.Trim().Should().Be(id.ToString("N"));
            (await Docker("rm", writer)).ExitCode.Should().Be(0);
            await RepositoryCleanup.ReleaseAsync(config, id, RepositoryArtifact.Digest(artifact), default);
            File.Exists(Path.Combine(stage, "artifact.json")).Should().BeTrue("private durable capture is retained after disposable custody is released");
            (await Docker("volume", "ls", "--format", "{{.Name}}")).Output.Split('\n').Should().NotContain(volume);
        }
        finally
        {
            // Names are task-generated, and exact execution labels are verified before disposal.
            foreach (var name in new[] { writer, keeper, RepositoryContainerPlan.TestName(id) })
            {
                var identity = await Docker("inspect", "--format", "{{index .Config.Labels \"domusmind.execution\"}}", name);
                if (identity.ExitCode == 0 && identity.Output.Trim() == id.ToString("N"))
                    (await Docker("rm", "--force", name)).ExitCode.Should().Be(0);
            }
            var volumeIdentity = await Docker("volume", "inspect", "--format", "{{index .Labels \"domusmind.execution\"}}", volume);
            if (volumeIdentity.ExitCode == 0 && volumeIdentity.Output.Trim() == id.ToString("N"))
                (await Docker("volume", "rm", volume)).ExitCode.Should().Be(0);
            Directory.Delete(home, recursive: true);
        }

        Task<LauncherCommandResult> Docker(params string[] args) => Command([FixedContainerPlan.DockerHost, .. args]);
        Task<LauncherCommandResult> Command(string[] args) => LauncherCommand.RunAsync("/usr/bin/docker", args, home, TimeSpan.FromSeconds(20), default);
    }
}
