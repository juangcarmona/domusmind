using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Release disposable custody only after the node acknowledges a captured digest; private evidence and intent remain.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryCleanup
{
    internal static async Task ReleaseAsync(LauncherConfiguration config, Guid id, string acknowledgedHash, CancellationToken ct)
    {
        var path = Path.Combine(FixedContainerPlan.DirectoryPath(config, id), "artifact.json");
        var artifact = JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(path, RepositoryPreparationProtocol.MaximumArtifactBytes),
            RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
        if (!RepositoryArtifactRules.Valid(artifact) || artifact!.ExecutionId != id || RepositoryArtifact.Digest(artifact) != acknowledgedHash)
            throw new IOException("Acknowledged capture differs.");
        if (!await RepositoryRecovery.StopAsync(config, id, ct)) throw new IOException("Preparation termination is unconfirmed.");
        foreach (var (name, label) in new[] { (FixedContainerPlan.Name(id), "domusmind.executor"),
            (RepositoryContainerPlan.TestName(id), "domusmind.preparation-test"), (WorkspaceCustodyPlan.Custodian(id), "domusmind.custodian") })
        {
            var state = await LauncherRuntime.InspectNamedAsync(config, id, name, label, RepositoryPreparationProtocol.Profile, ct);
            if (!state.Exists) continue;
            if (!state.Stopped)
            {
                if (label != "domusmind.custodian") throw new IOException("Preparation is still active.");
                await LauncherRuntime.DockerAsync(config, ["kill", name], ct);
                if (!(await LauncherRuntime.InspectNamedAsync(config, id, name, label, RepositoryPreparationProtocol.Profile, ct)).Stopped)
                    throw new IOException("Custodian termination is unconfirmed.");
            }
            if ((await LauncherRuntime.DockerAsync(config, ["rm", name], ct)).ExitCode != 0)
                throw new IOException("Disposable container removal is unconfirmed.");
        }
        var volumes = await LauncherRuntime.DockerAsync(config, ["volume", "ls", "--format", "{{.Name}}"], ct);
        if (volumes.ExitCode != 0) throw new IOException("Workspace inventory is unknown.");
        if (!volumes.Output.Split('\n').Any(name => name.Trim() == WorkspaceCustodyPlan.Volume(id))) return;
        await RepositoryCustody.VerifyVolumeAsync(config, id, ct);
        var users = await LauncherRuntime.DockerAsync(config, ["container", "ls", "--all", "--filter", "volume=" + WorkspaceCustodyPlan.Volume(id), "--format", "{{.ID}}"], ct);
        if (users.ExitCode != 0 || !string.IsNullOrWhiteSpace(users.Output)) throw new IOException("Workspace still has a dependent container.");
        if ((await LauncherRuntime.DockerAsync(config, ["volume", "rm", WorkspaceCustodyPlan.Volume(id)], ct)).ExitCode != 0)
            throw new IOException("Workspace removal is unconfirmed.");
    }
}
