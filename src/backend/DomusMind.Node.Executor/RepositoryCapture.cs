using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Collect actual files through the retained read-only custodian without extracting tar onto the host.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryCapture
{
    internal static async Task<RepositorySourceFile[]> ReadAsync(LauncherConfiguration config, Guid id,
        RepositorySourceSnapshot source, CancellationToken ct)
    {
        await RepositoryCustody.VerifyVolumeAsync(config, id, ct);
        var custodian = await LauncherRuntime.InspectNamedAsync(config, id, WorkspaceCustodyPlan.Custodian(id),
            "domusmind.custodian", RepositoryPreparationProtocol.Profile, ct);
        if (!custodian.Exists || !custodian.Running) throw new IOException("Uncaptured workspace custody is unavailable.");
        const string mount = "{{range .Mounts}}{{if eq .Destination \"/workspace\"}}{{.Name}}|{{.RW}}{{end}}{{end}}";
        var mounted = await LauncherRuntime.DockerAsync(config, ["inspect", "--format", mount, WorkspaceCustodyPlan.Custodian(id)], ct);
        if (mounted.ExitCode != 0 || mounted.Output.Trim() != WorkspaceCustodyPlan.Volume(id) + "|false")
            throw new IOException("Custodian source mount differs.");
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(5));
        using var process = Process.Start(LauncherCommand.Start("/usr/bin/docker",
            [FixedContainerPlan.DockerHost, "cp", WorkspaceCustodyPlan.Custodian(id) + ":/workspace/.", "-"], config.StateDirectory))
            ?? throw new IOException("Collection did not start.");
        process.StandardInput.Close();
        using var bytes = new MemoryStream();
        var errors = DrainAsync(process.StandardError, bound.Token);
        try
        {
            var buffer = new byte[8192];
            int read;
            while ((read = await process.StandardOutput.BaseStream.ReadAsync(buffer, bound.Token)) != 0)
            {
                if (bytes.Length + read > RepositoryArchive.MaximumArchiveBytes) throw new InvalidDataException("Captured archive exceeds its bound.");
                bytes.Write(buffer, 0, read);
            }
            await process.WaitForExitAsync(bound.Token);
            await errors;
            if (process.ExitCode != 0) throw new IOException("Collection did not complete.");
            return RepositoryArchive.Read(bytes.ToArray(), source, id);
        }
        finally
        {
            bound.Cancel();
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            try { await errors; } catch (OperationCanceledException) { }
        }
    }

    internal static async Task<string> RetainAsync(LauncherConfiguration config, RepositoryPreparationArtifact artifact, CancellationToken ct)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(artifact, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
        if (bytes.Length > RepositoryPreparationProtocol.MaximumArtifactBytes) throw new InvalidDataException("Review artifact exceeds its bound.");
        var directory = FixedContainerPlan.DirectoryPath(config, artifact.ExecutionId);
        var path = Path.Combine(directory, "artifact.json");
        if (File.Exists(path))
        {
            if (!RepositoryInstallation.ReadBounded(path, RepositoryPreparationProtocol.MaximumArtifactBytes).AsSpan().SequenceEqual(bytes))
                throw new IOException("An immutable capture already differs.");
            return RepositoryArtifact.Digest(artifact);
        }
        var pending = Path.Combine(directory, "artifact-pending-" + Guid.NewGuid().ToString("N"));
        await using (var file = LauncherStaging.Create(pending))
        {
            await file.WriteAsync(bytes, ct);
            file.Flush(flushToDisk: true);
        }
        File.Move(pending, path, overwrite: false);
        ExecutionDirectory.Flush(directory);
        return RepositoryArtifact.Digest(artifact);
    }

    private static async Task DrainAsync(StreamReader stream, CancellationToken ct)
    {
        var buffer = new char[1024];
        var count = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, ct)) != 0)
            if ((count += read) > 16384) throw new InvalidDataException("Collection error output exceeds its bound.");
    }
}
