using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text.Json;

namespace DomusMind.Api.Tests.Operation;

/// <summary>One opt-in transient user unit, private files and bounded lifetime; never selects an existing service.</summary>
[SupportedOSPlatform("linux")]
internal sealed class DisposableUserService : IAsyncDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "domusmind-658-" + Guid.NewGuid().ToString("N"));
    public string Unit { get; } = "domusmind-658-" + Guid.NewGuid().ToString("N") + ".service";
    public string Systemctl => Path.Combine(directory, "systemctl-user");
    public string Journal => Path.Combine(directory, "journal");
    public string PolicyPath => Path.Combine(directory, "policy.json");
    private string StartsPath => Path.Combine(directory, "starts");
    private bool submitted;

    public static async Task<DisposableUserService> StartAsync()
    {
        var service = new DisposableUserService();
        try { await service.StartUnitAsync(); return service; }
        catch { await service.DisposeAsync(); throw; }
    }

    private async Task StartUnitAsync()
    {
        Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        await File.WriteAllTextAsync(Systemctl, "#!/bin/sh\nexec /usr/bin/systemctl --user \"$@\"\n");
        File.SetUnixFileMode(Systemctl, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var script = Path.Combine(directory, "service.py");
        await File.WriteAllTextAsync(script, """
            import os, sys, time
            with open(sys.argv[1], "a", encoding="utf-8") as receipt:
                receipt.write("start\n")
                receipt.flush()
                os.fsync(receipt.fileno())
            time.sleep(300)
            """);
        await File.WriteAllTextAsync(PolicyPath, JsonSerializer.Serialize(new {
            version = "658-user-test", readings = Array.Empty<object>(),
            actions = new[] { new { id = "restart-service", arguments = new { unit = Unit } } }
        }));
        submitted = true;
        var started = await RunAsync("/usr/bin/systemd-run", "--user", "--quiet", "--unit", Unit,
            "--property=Type=exec", "--property=Restart=no", "--property=RuntimeMaxSec=90",
            "--property=TimeoutStopSec=5", "--property=NoNewPrivileges=yes", "--",
            "/usr/bin/python3", script, StartsPath);
        if (started.ExitCode != 0) throw new InvalidOperationException("Disposable user unit failed to start: " + started.Error);
        await WaitForStartsAsync(1);
    }

    public int Starts => File.Exists(StartsPath) ? File.ReadAllLines(StartsPath).Length : 0;

    public async Task WaitForStartsAsync(int expected)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (Starts < expected) await Task.Delay(50, limit.Token);
        Starts.Should().Be(expected);
    }

    public async Task<string> InvocationAsync()
    {
        var result = await RunAsync("/usr/bin/systemctl", "--user", "show", "--property=InvocationID", "--value", "--", Unit);
        result.ExitCode.Should().Be(0, result.Error);
        return result.Output.Trim();
    }

    private static async Task<(int ExitCode, string Output, string Error)> RunAsync(string executable, params string[] arguments)
    {
        var info = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Test process did not start.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try { await process.WaitForExitAsync(limit.Token); }
        catch { if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); } throw; }
        return (process.ExitCode, await output, await error);
    }

    public async ValueTask DisposeAsync()
    {
        if (submitted)
        {
            await RunAsync("/usr/bin/systemctl", "--user", "stop", "--", Unit);
            var state = await RunAsync("/usr/bin/systemctl", "--user", "show", "--property=ActiveState", "--value", "--", Unit);
            if (state.ExitCode != 0 || state.Output.Trim() is not ("inactive" or "failed"))
                throw new InvalidOperationException("Could not establish that the disposable unit stopped; retained its directory: " + directory);
            await RunAsync("/usr/bin/systemctl", "--user", "reset-failed", "--", Unit);
        }
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}
