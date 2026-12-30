using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>One fixed test attempt in its own credential-free sandbox; an intent without a receipt never reruns.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryTestRunner
{
    internal static async Task<PreparationTestObservation> RunAsync(LauncherConfiguration config, Guid id, string recipeHash, CancellationToken ct)
    {
        var directory = FixedContainerPlan.DirectoryPath(config, id);
        var intent = Path.Combine(directory, "test-intent.json");
        if (File.Exists(intent)) return Read(config, id, recipeHash);
        await WriteAsync(intent, new(recipeHash, "unknown", null, DateTimeOffset.UtcNow, null, null,
            RepositoryPreparationProtocol.TestCommand), ct);
        var prior = await InspectAsync(config, id, ct);
        if (prior.Exists) throw new IOException("A previous test requires reconciliation.");
        if ((await RepositoryCustody.Command(config, RepositoryContainerPlan.CreateTest(config, id), ct)).ExitCode != 0)
            throw new IOException("Test creation is unconfirmed.");
        var completed = await LauncherCommand.RunAsync("/usr/bin/systemd-run",
            RepositoryContainerPlan.TestGuard(id, UnixPeerIdentity.CurrentUserId != 0), config.StateDirectory,
            TimeSpan.FromSeconds(15), ct, captureErrors: true);
        if (!await StopAsync(config, id, ct)) throw new IOException("Test termination is unconfirmed.");
        const string fields = "{{.State.Status}}|{{.State.ExitCode}}|{{.State.StartedAt}}|{{.State.FinishedAt}}";
        var state = await LauncherRuntime.DockerAsync(config, ["inspect", "--format", fields, RepositoryContainerPlan.TestName(id)], ct);
        var values = state.Output.Trim().Split('|');
        if (state.ExitCode != 0 || values.Length != 4 || values[0] != "exited"
            || !int.TryParse(values[1], NumberStyles.None, CultureInfo.InvariantCulture, out var exitCode) || exitCode is < 0 or > 255
            || !DateTimeOffset.TryParse(values[2], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var started)
            || !DateTimeOffset.TryParse(values[3], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var finished)
            || started.Year < 2020 || finished < started) throw new IOException("Test command outcome is unconfirmed.");
        var output = Encoding.UTF8.GetBytes(completed.Output);
        var error = Encoding.UTF8.GetBytes(completed.Error ?? "");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.ASCII.GetBytes(output.Length.ToString(CultureInfo.InvariantCulture) + ":"));
        hash.AppendData(output);
        hash.AppendData(Encoding.ASCII.GetBytes(error.Length.ToString(CultureInfo.InvariantCulture) + ":"));
        hash.AppendData(error);
        var observation = new PreparationTestObservation(recipeHash, "exited", exitCode, started, finished,
            Convert.ToHexStringLower(hash.GetHashAndReset()), RepositoryPreparationProtocol.TestCommand);
        await WriteAsync(Path.Combine(directory, "test-receipt.json"), observation, ct);
        return observation;
    }

    internal static PreparationTestObservation Read(LauncherConfiguration config, Guid id, string recipeHash)
    {
        var directory = FixedContainerPlan.DirectoryPath(config, id);
        foreach (var name in new[] { "test-receipt.json", "test-intent.json" })
        {
            var path = Path.Combine(directory, name);
            if (!File.Exists(path)) continue;
            var receipt = JsonSerializer.Deserialize(RepositoryInstallation.ReadBounded(path, 4096), RepositoryPreparationJson.Default.PreparationTestObservation);
            if (receipt?.RecipeSha256 != recipeHash) throw new InvalidDataException("Stored test identity differs.");
            return receipt;
        }
        return new(recipeHash, "not-run", null, null, null, null);
    }

    internal static Task<LauncherRuntimeState> InspectAsync(LauncherConfiguration config, Guid id, CancellationToken ct) =>
        LauncherRuntime.InspectNamedAsync(config, id, RepositoryContainerPlan.TestName(id), "domusmind.preparation-test", RepositoryPreparationProtocol.Profile, ct);

    internal static async Task<bool> StopAsync(LauncherConfiguration config, Guid id, CancellationToken ct)
    {
        var before = await InspectAsync(config, id, ct);
        if (before.Stopped) return true;
        await LauncherRuntime.DockerAsync(config, ["kill", RepositoryContainerPlan.TestName(id)], ct);
        return (await InspectAsync(config, id, ct)).Stopped;
    }

    private static async Task WriteAsync(string path, PreparationTestObservation receipt, CancellationToken ct)
    {
        var pending = path + ".pending-" + Guid.NewGuid().ToString("N");
        await using (var file = LauncherStaging.Create(pending))
        {
            await file.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(receipt, RepositoryPreparationJson.Default.PreparationTestObservation), ct);
            file.Flush(flushToDisk: true);
        }
        File.Move(pending, path, overwrite: false);
        ExecutionDirectory.Flush(Path.GetDirectoryName(path)!);
    }
}
