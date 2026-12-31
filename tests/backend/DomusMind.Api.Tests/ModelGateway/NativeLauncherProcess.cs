using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.ModelGateway;

/// <summary>Disposable user-manager installation. It does not qualify separate resident OS accounts or node mTLS.</summary>
[SupportedOSPlatform("linux")]
internal sealed class NativeLauncherProcess : IAsyncDisposable
{
    internal string Root { get; } = Path.Combine("/tmp", "dm660-" + Guid.NewGuid().ToString("N"));
    internal string SocketPath => Path.Combine(Root, "run", "control.sock");
    internal List<Guid> Executions { get; } = [];
    private Process? process;
    private Task<string>? output;
    private Task<string>? errors;

    internal static async Task<NativeLauncherProcess> StartAsync(string engine, string worker, CancellationToken ct,
        RepositorySourceSnapshot? source = null, string? recipe = null, NativeApplicationTarget? application = null)
    {
        var host = new NativeLauncherProcess();
        try
        {
            foreach (var directory in new[] { host.Root, Path.Combine(host.Root, "run"), Path.Combine(host.Root, "state") })
                Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var engineCopy = Path.Combine(host.Root, "opencode");
            var workerCopy = Path.Combine(host.Root, "worker");
            File.Copy(engine, engineCopy); File.Copy(worker, workerCopy);
            foreach (var path in new[] { engineCopy, workerCopy })
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserExecute | UnixFileMode.GroupRead
                    | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            using var workerFile = File.OpenRead(workerCopy);
            var config = Path.Combine(host.Root, "config.json");
            if (source is not null)
            {
                await File.WriteAllBytesAsync(Path.Combine(host.Root, "source.json"),
                    JsonSerializer.SerializeToUtf8Bytes(source, RepositoryPreparationJson.Default.RepositorySourceSnapshot), ct);
                await File.WriteAllTextAsync(Path.Combine(host.Root, "recipe.mjs"), recipe ?? throw new ArgumentNullException(nameof(recipe)), ct);
                foreach (var name in new[] { "source.json", "recipe.mjs" })
                    File.SetUnixFileMode(Path.Combine(host.Root, name), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            await File.WriteAllTextAsync(config, JsonSerializer.Serialize(new
            {
                version = 1, enabled = true, nodeUserId = UnixPeerIdentity.CurrentUserId, socketPath = host.SocketPath,
                stateDirectory = Path.Combine(host.Root, "state"), engineBinary = engineCopy, workerBinary = workerCopy,
                workerSha256 = Convert.ToHexStringLower(await SHA256.HashDataAsync(workerFile, ct)),
                capacityReport = Environment.GetEnvironmentVariable("DOMUSMIND_CAPACITY_REPORT") ?? "/run/storage-capacity.json",
                storageGuard = Environment.GetEnvironmentVariable("DOMUSMIND_STORAGE_GUARD") ?? "/usr/local/libexec/storage-guard",
                repository = source is null ? null : new { version = 1, enabled = true, workspaceId = source.WorkspaceId,
                    revision = Guid.NewGuid(), sourceFile = Path.Combine(host.Root, "source.json"), testRecipeFile = Path.Combine(host.Root, "recipe.mjs") },
                application = application is null ? null : new { version = 1, enabled = true, targetId = application.Id, revision = application.Revision,
                    label = "Disposable application checkout", repositoryDirectory = application.Directory, sourcePath = application.SourcePath,
                    repositoryFullName = application.RepositoryFullName, repositoryId = application.RepositoryId, baseRevision = application.BaseRevision }
            }), ct);
            File.SetUnixFileMode(config, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            var start = new ProcessStartInfo(workerCopy) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add("serve"); start.ArgumentList.Add(config);
            start.Environment.Clear(); start.Environment["PATH"] = "/usr/bin:/bin"; start.Environment["HOME"] = host.Root;
            host.process = Process.Start(start) ?? throw new IOException("Native launcher did not start.");
            host.output = host.process.StandardOutput.ReadToEndAsync(ct); host.errors = host.process.StandardError.ReadToEndAsync(ct);
            while (!File.Exists(host.SocketPath))
            {
                if (host.process.HasExited) throw new IOException("Native launcher rejected its installation.");
                await Task.Delay(50, ct);
            }
            await using var channel = await host.ConnectAsync(ct);
            await SendAsync(channel, new(1, "availability", Guid.Empty, 0, NodeExecutionProtocol.Profile), ct);
            (await ReadAsync(channel, ct)).Ready.Should().BeTrue();
            return host;
        }
        catch { await host.DisposeAsync(); throw; }
    }

    internal async Task<ExecutionChannel> ConnectAsync(CancellationToken ct)
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(SocketPath), ct);
            UnixPeerIdentity.UserId(socket).Should().Be(UnixPeerIdentity.CurrentUserId);
            return new(new NetworkStream(socket, ownsSocket: true));
        }
        catch { socket.Dispose(); throw; }
    }

    internal static Task SendAsync(ExecutionChannel channel, LocalExecutionMessage message, CancellationToken ct) =>
        channel.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(message, LocalExecutionJson.Default.LocalExecutionMessage), ct);
    internal static async Task<LocalExecutionMessage> ReadAsync(ExecutionChannel channel, CancellationToken ct) =>
        JsonSerializer.Deserialize(await channel.ReadAsync(ct) ?? throw new IOException("Launcher connection closed."),
            LocalExecutionJson.Default.LocalExecutionMessage) ?? throw new IOException("Launcher reply missing.");

    internal static async Task<string> DockerAsync(string[] args)
    {
        var start = new ProcessStartInfo("/usr/bin/docker") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("--host=unix:///var/run/docker.sock");
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var command = Process.Start(start)!;
        var stdout = command.StandardOutput.ReadToEndAsync(); var stderr = command.StandardError.ReadToEndAsync();
        try { await command.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10)); }
        catch { command.Kill(entireProcessTree: true); throw; }
        await stderr;
        if (command.ExitCode != 0) throw new IOException("Qualification runtime command failed.");
        return await stdout;
    }

    public async ValueTask DisposeAsync()
    {
        // The launcher keeps private state; cleanup belongs to this explicitly disposable qualification only.
        if (process is not null)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            if (output is not null) await ObserveAsync(output);
            if (errors is not null)
            {
                await ObserveAsync(errors);
                if (errors.IsCompletedSuccessfully && errors.Result.Length <= 1024) Console.WriteLine("Launcher metadata: " + errors.Result);
            }
            process.Dispose();
        }
        var journal = Path.Combine(Root, "state", "journal");
        if (Directory.Exists(journal))
            foreach (var directory in Directory.EnumerateDirectories(journal))
                if (Guid.TryParseExact(Path.GetFileName(directory), "N", out var id) && !Executions.Contains(id)) Executions.Add(id);
        foreach (var id in Executions)
        {
          foreach (var name in new[] { "domusmind-engine-" + id.ToString("N"), "domusmind-preparation-test-" + id.ToString("N"), "domusmind-preparation-" + id.ToString("N") + "-custodian" })
          {
            var found = await DockerAsync(["container", "ls", "--all", "--filter", "name=^/" + name + "$", "--format", "{{.ID}}"]);
            if (string.IsNullOrWhiteSpace(found)) continue;
            var label = await DockerAsync(["inspect", "--format", "{{index .Config.Labels \"domusmind.execution\"}}", name]);
            label.Trim().Should().Be(id.ToString("N"));
            if ((await DockerAsync(["inspect", "--format", "{{.State.Running}}", name])).Trim() == "true") await DockerAsync(["kill", name]);
            (await DockerAsync(["inspect", "--format", "{{.State.Running}}|{{.State.Pid}}", name])).Trim().Should().Be("false|0");
            await DockerAsync(["rm", name]);
          }
          var volume = "domusmind-preparation-" + id.ToString("N") + "-source";
          var present = await DockerAsync(["volume", "ls", "--format", "{{.Name}}"]);
          if (present.Split('\n').Any(n => n.Trim() == volume))
          {
              (await DockerAsync(["volume", "inspect", "--format", "{{index .Labels \"domusmind.execution\"}}", volume])).Trim().Should().Be(id.ToString("N"));
              await DockerAsync(["volume", "rm", volume]);
          }
        }
        if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
    }

    private static async Task ObserveAsync(Task task)
    {
        try { await task; } catch (OperationCanceledException) { }
    }
}

internal sealed record NativeApplicationTarget(Guid Id, Guid Revision, string Directory, string SourcePath,
    string RepositoryFullName, long RepositoryId, string BaseRevision);
