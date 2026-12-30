using System.Diagnostics;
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
        var home = Path.Combine(Path.GetTempPath(), "dm661-custody-" + id.ToString("N"));
        ExecutionDirectory.EnsurePrivate(home);
        var writer = "domusmind-661-writer-" + id.ToString("N");
        var volume = WorkspaceCustodyPlan.Volume(id);
        var keeper = WorkspaceCustodyPlan.Custodian(id);
        try
        {
            foreach (var mode in new[] { "admit", "containers" })
                (await LauncherCommand.RunAsync("/usr/local/libexec/bastion-storage-guard", [mode], home, TimeSpan.FromSeconds(5), default)).ExitCode.Should().Be(0);
            (await Command(WorkspaceCustodyPlan.CreateVolume(id))).ExitCode.Should().Be(0);
            (await Command(WorkspaceCustodyPlan.CreateCustodian(id))).ExitCode.Should().Be(0);
            (await Docker("start", keeper)).ExitCode.Should().Be(0);
            const string script = "const f=require('fs'); f.mkdirSync('/workspace/src'); f.writeFileSync('/workspace/src/example.js','changed\\n');"
                + "let bytes=false,inodes=false,n=0; try{f.writeFileSync('/workspace/fill',Buffer.alloc(9*1024*1024))}catch(e){if(e.code!=='ENOSPC')throw e;bytes=true}"
                + "const length=f.statSync('/workspace/fill').size; f.unlinkSync('/workspace/fill'); f.mkdirSync('/workspace/inodes');"
                + "try{for(;n<512;n++)f.writeFileSync('/workspace/inodes/f'+n,'')}catch(e){if(e.code!=='ENOSPC')throw e;inodes=true}"
                + "f.rmSync('/workspace/inodes',{recursive:true}); console.log(JSON.stringify({bytes,inodes,length,n}));";
            var written = await Docker("run", "--pull", "never", "--name", writer, "--label", "codex.task=domusmind-661-custody",
                "--label", "domusmind.execution=" + id.ToString("N"), "--network", "none", "--read-only", "--user", "10000:10000",
                "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--memory", "134217728", "--memory-swap", "134217728",
                "--cpus", "0.5", "--pids-limit", "32", "--log-driver", "none", "--mount", WorkspaceCustodyPlan.Mount(id),
                NodeExecutionProtocol.RuntimeImage, "node", "-e", script);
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
            var archive = await Capture();
            var source = RepositorySnapshotTests.Source();
            var actual = RepositoryArchive.Read(archive, source);
            var artifact = RepositoryArtifact.Capture(id, source, RepositorySnapshot.Digest(source), actual,
                new(source.TestRecipeSha256, "not-run", null, null, null, null), null);
            artifact.Changes.Should().Contain(c => c.Path == "src/example.js" && c.After == "changed\n");
            RepositoryArtifact.Digest(artifact).Should().HaveLength(64);
        }
        finally
        {
            // Names are task-generated, and exact execution labels are verified before disposal.
            foreach (var name in new[] { writer, keeper })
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
        async Task<byte[]> Capture()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var process = Process.Start(LauncherCommand.Start("/usr/bin/docker",
                [FixedContainerPlan.DockerHost, "cp", keeper + ":/workspace/.", "-"], home))!;
            process.StandardInput.Close();
            using var output = new MemoryStream();
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            try
            {
                var buffer = new byte[8192];
                int length;
                while ((length = await process.StandardOutput.BaseStream.ReadAsync(buffer, timeout.Token)) > 0)
                {
                    if (output.Length + length > RepositoryArchive.MaximumArchiveBytes) throw new InvalidDataException("Capture exceeds bound.");
                    output.Write(buffer, 0, length);
                }
                await process.WaitForExitAsync(timeout.Token);
                (await errors).Should().BeEmpty();
                process.ExitCode.Should().Be(0);
                return output.ToArray();
            }
            finally { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        }
    }
}
