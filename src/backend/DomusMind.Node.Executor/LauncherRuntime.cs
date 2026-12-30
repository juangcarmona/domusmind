using System.Globalization;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

internal sealed record LauncherRuntimeState(bool Exists, bool Stopped, bool Running = false);

/// <summary>Inspect identity before touching a deterministic container. Failure is never evidence of absence.</summary>
internal static class LauncherRuntime
{
    internal static async Task<bool> IsIdleAsync(LauncherConfiguration config, CancellationToken ct)
    {
        var active = await DockerAsync(config, ["container", "ls", "--filter", "label=domusmind.executor=v1", "--filter", "status=running", "--format", "{{.ID}}"], ct);
        return active.ExitCode == 0 && string.IsNullOrWhiteSpace(active.Output);
    }

    internal static Task<LauncherRuntimeState> InspectAsync(LauncherConfiguration config, Guid id, CancellationToken ct,
        string profile = NodeExecutionProtocol.Profile) => InspectNamedAsync(config, id, FixedContainerPlan.Name(id), "domusmind.executor", profile, ct);

    internal static async Task<LauncherRuntimeState> InspectNamedAsync(LauncherConfiguration config, Guid id, string name,
        string identityLabel, string profile, CancellationToken ct)
    {
        var present = await DockerAsync(config, ["container", "ls", "--all", "--filter", "name=^/" + name + "$", "--format", "{{.ID}}"], ct);
        if (present.ExitCode != 0) throw new IOException("Runtime availability is unknown.");
        if (string.IsNullOrWhiteSpace(present.Output)) return new(false, true);
        var fields = "{{index .Config.Labels \"" + identityLabel + "\"}}|{{index .Config.Labels \"domusmind.execution\"}}|"
            + "{{index .Config.Labels \"domusmind.profile\"}}|{{.State.Running}}|{{.State.Pid}}";
        var inspected = await DockerAsync(config, ["container", "inspect", "--format", fields, name], ct);
        var values = inspected.Output.Trim().Split('|');
        if (inspected.ExitCode != 0 || values.Length != 5 || values[0] != "v1" || values[1] != id.ToString("N")
            || values[2] != profile || !bool.TryParse(values[3], out var running)
            || !int.TryParse(values[4], NumberStyles.None, CultureInfo.InvariantCulture, out var pid) || pid < 0)
            throw new IOException("Runtime identity or state is unknown.");
        return new(true, !running && pid == 0, running && pid > 0);
    }

    internal static async Task<bool> StopAsync(LauncherConfiguration config, Guid id, CancellationToken ct, string profile = NodeExecutionProtocol.Profile)
    {
        var state = await InspectAsync(config, id, ct, profile);
        if (state.Stopped) return true;
        await DockerAsync(config, ["kill", FixedContainerPlan.Name(id)], ct);
        return (await InspectAsync(config, id, ct, profile)).Stopped;
    }

    internal static Task<LauncherCommandResult> DockerAsync(LauncherConfiguration config, string[] arguments, CancellationToken ct) =>
        LauncherCommand.RunAsync("/usr/bin/docker", [FixedContainerPlan.DockerHost, .. arguments], config.StateDirectory, TimeSpan.FromSeconds(5), ct);
}
