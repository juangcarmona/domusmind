using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

[SupportedOSPlatform("linux")]
internal static class LauncherReadiness
{
    internal static async Task<bool> CheckAsync(LauncherConfiguration config, CancellationToken ct, string runtimeImage = NodeExecutionProtocol.RuntimeImage)
    {
        if (!await InstalledAsync(config, ct, containerExecution: true)) return false;
        var image = await LauncherCommand.RunAsync("/usr/bin/docker", [FixedContainerPlan.DockerHost, "image", "inspect", "--format", "{{.Id}}", runtimeImage],
            config.StateDirectory, TimeSpan.FromSeconds(5), ct);
        return image.ExitCode == 0 && image.Output.Trim() == runtimeImage && await LauncherRuntime.IsIdleAsync(config, ct);
    }

    internal static Task<bool> CheckApplicationAsync(LauncherConfiguration config, CancellationToken ct) =>
        InstalledAsync(config, ct, containerExecution: false);

    private static async Task<bool> InstalledAsync(LauncherConfiguration config, CancellationToken ct, bool containerExecution)
    {
        if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture != Architecture.X64 || !config.Enabled) return false;
        var owner = UnixPeerIdentity.CurrentUserId;
        if (!(containerExecution ? new[] { config.EngineBinary, config.WorkerBinary, config.StorageGuard, "/usr/bin/docker", "/usr/bin/systemd-run" }
                : new[] { config.WorkerBinary, config.StorageGuard })
            .All(path => UnixFileOwnership.IsAdministratorFile(path, owner, executable: true))) return false;
        if (!UnixFileOwnership.IsAdministratorFile(config.CapacityReport, owner, executable: false)
            || new FileInfo(config.CapacityReport).Length > 65536) return false;
        var capacity = JsonNode.Parse(await File.ReadAllTextAsync(config.CapacityReport, ct));
        if (capacity?["admit_development"] is not JsonValue admitted || !admitted.TryGetValue<bool>(out var open) || !open
            || capacity["boot_id"] is not JsonValue boot || !boot.TryGetValue<string>(out var bootId)
            || bootId != (await File.ReadAllTextAsync("/proc/sys/kernel/random/boot_id", ct)).Trim()
            || capacity["observed_monotonic"] is not JsonValue observed || !observed.TryGetValue<double>(out var stamp)
            || !double.IsFinite(stamp)) return false;
        var age = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency - stamp;
        if (age is < 0 or > 180) return false;
        using var worker = File.OpenRead(config.WorkerBinary);
        if (!string.Equals(Convert.ToHexStringLower(await SHA256.HashDataAsync(worker, ct)), config.WorkerSha256, StringComparison.OrdinalIgnoreCase)) return false;
        if (containerExecution)
        {
            using var engine = File.OpenRead(config.EngineBinary);
            if (Convert.ToHexStringLower(await SHA256.HashDataAsync(engine, ct)) != NodeExecutionProtocol.EngineSha256) return false;
        }
        foreach (var mode in containerExecution ? new[] { "admit", "containers" } : new[] { "admit" })
        {
            var guard = await LauncherCommand.RunAsync(config.StorageGuard, [mode], config.StateDirectory, TimeSpan.FromSeconds(5), ct);
            if (guard.ExitCode != 0) return false;
        }
        return true;
    }
}
