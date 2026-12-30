using System.Runtime.Versioning;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One labelled, kernel-bounded volume. An ambiguous create is retained, never silently replaced.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryCustody
{
    internal static int Retained(LauncherConfiguration config) => Directory.EnumerateDirectories(config.StateDirectory)
        .Where(path => Guid.TryParseExact(Path.GetFileName(path), "N", out _))
        .Where(path => File.Exists(Path.Combine(path, "preparation.json"))).Take(RepositoryPreparationProtocol.MaximumRetained + 1).Count();

    internal static async Task CreateAsync(LauncherConfiguration config, Guid id, CancellationToken ct)
    {
        if (Retained(config) > RepositoryPreparationProtocol.MaximumRetained) throw new IOException("Preparation retention is full.");
        var volumes = await LauncherRuntime.DockerAsync(config, ["volume", "ls", "--format", "{{.Name}}"], ct);
        if (volumes.ExitCode != 0 || volumes.Output.Split('\n').Any(name => name.Trim() == WorkspaceCustodyPlan.Volume(id)))
            throw new IOException("Workspace presence requires reconciliation.");
        var created = await Command(config, WorkspaceCustodyPlan.CreateVolume(id), ct);
        if (created.ExitCode != 0) throw new IOException("Workspace creation is unconfirmed.");
        await VerifyVolumeAsync(config, id, ct);
        if ((await Command(config, WorkspaceCustodyPlan.CreateCustodian(id), ct)).ExitCode != 0
            || (await LauncherRuntime.DockerAsync(config, ["start", WorkspaceCustodyPlan.Custodian(id)], ct)).ExitCode != 0)
            throw new IOException("Workspace custody is unconfirmed.");
    }

    internal static async Task VerifyVolumeAsync(LauncherConfiguration config, Guid id, CancellationToken ct)
    {
        const string fields = "{{.Driver}}|{{index .Labels \"domusmind.workspace\"}}|{{index .Labels \"domusmind.execution\"}}|"
            + "{{index .Labels \"domusmind.profile\"}}|{{index .Options \"type\"}}|{{index .Options \"device\"}}|{{index .Options \"o\"}}";
        var inspected = await LauncherRuntime.DockerAsync(config, ["volume", "inspect", "--format", fields, WorkspaceCustodyPlan.Volume(id)], ct);
        var expected = $"local|v1|{id:N}|{RepositoryPreparationProtocol.Profile}|tmpfs|tmpfs|{WorkspaceCustodyPlan.Options}";
        if (inspected.ExitCode != 0 || inspected.Output.Trim() != expected) throw new IOException("Workspace identity or bounds differ.");
    }

    internal static Task<LauncherCommandResult> Command(LauncherConfiguration config, string[] arguments, CancellationToken ct) =>
        LauncherCommand.RunAsync("/usr/bin/docker", arguments, config.StateDirectory, TimeSpan.FromSeconds(5), ct);
}
