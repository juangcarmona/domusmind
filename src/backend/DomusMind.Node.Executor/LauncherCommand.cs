using System.Diagnostics;
using System.Text;

namespace DomusMind.Node.Executor;

internal sealed record LauncherCommandResult(int ExitCode, string Output, string? Error = null);

/// <summary>Fixed administrative programs only. Model/node data never selects the executable or enters a shell.</summary>
internal static class LauncherCommand
{
    internal static ProcessStartInfo Start(string executable, IEnumerable<string> arguments, string home)
    {
        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        start.Environment.Clear();
        start.Environment["PATH"] = "/usr/bin:/bin";
        start.Environment["HOME"] = home;
        start.Environment["DOCKER_CONFIG"] = Path.Combine(home, ".docker");
        start.Environment["LANG"] = "C.UTF-8";
        if (OperatingSystem.IsLinux() && DomusMind.Node.Execution.UnixPeerIdentity.CurrentUserId is var uid && uid != 0)
        {
            var runtime = "/run/user/" + uid.ToString(System.Globalization.CultureInfo.InvariantCulture);
            start.Environment["XDG_RUNTIME_DIR"] = runtime;
            start.Environment["DBUS_SESSION_BUS_ADDRESS"] = "unix:path=" + runtime + "/bus";
        }
        return start;
    }

    internal static async Task<LauncherCommandResult> RunAsync(string executable, IEnumerable<string> arguments, string home,
        TimeSpan timeout, CancellationToken ct, bool captureErrors = false)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(timeout);
        using var process = Process.Start(Start(executable, arguments, home)) ?? throw new IOException("Administrative program did not start.");
        process.StandardInput.Close();
        var output = ReadAsync(process.StandardOutput, bound);
        var errors = ReadAsync(process.StandardError, bound);
        try
        {
            await Task.WhenAll(output, errors, process.WaitForExitAsync(bound.Token));
            return new(process.ExitCode, await output, captureErrors ? await errors : null);
        }
        finally
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        }
    }

    private static async Task<string> ReadAsync(StreamReader stream, CancellationTokenSource bound)
    {
        var text = new StringBuilder();
        var buffer = new char[2048];
        try
        {
            int read;
            while ((read = await stream.ReadAsync(buffer, bound.Token)) != 0)
            {
                if (text.Length + read > 131072) throw new InvalidDataException("Administrative output exceeds its bound.");
                text.Append(buffer, 0, read);
            }
            return text.ToString();
        }
        catch { bound.Cancel(); throw; }
    }
}
