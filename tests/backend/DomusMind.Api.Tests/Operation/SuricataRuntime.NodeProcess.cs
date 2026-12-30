using System.Diagnostics;
using DomusMind.Node.Hosting;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;

namespace DomusMind.Api.Tests.Operation;

internal sealed partial class SuricataRuntime
{
    private Process? nodeProcess;
    public string NativeNodeMetadata { get; private set; } = "";

    private void ConfigureOrdinaryPollTiming(WebApplication app)
    {
        if (firstOrdinaryPoll is null) return;
        var first = 0;
        app.Use(async (http, next) =>
        {
            if (http.Request.Path == NodeRoutes.Claim && Interlocked.Exchange(ref first, 1) == 0)
                await firstOrdinaryPoll.WaitAsync(http.RequestAborted);
            await next(http);
        });
    }

    private Task<int> RunNodeAsync() => nodeBinary is null
        ? NodeHost.RunAsync(["run", files!.ConfigPath], TextWriter.Null, nodeErrors, stop.Token, TimeSpan.FromMilliseconds(100))
        : RunNativeNodeAsync(nodeBinary);

    private async Task<int> RunNativeNodeAsync(string binary)
    {
        var start = new ProcessStartInfo(binary)
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true
        };
        start.ArgumentList.Add("run"); start.ArgumentList.Add(files!.ConfigPath);
        start.Environment.Clear(); start.Environment["PATH"] = "/usr/bin:/bin"; start.Environment["HOME"] = files.Directory;
        using var process = Process.Start(start) ?? throw new IOException("Native node did not start.");
        nodeProcess = process;
        process.StandardInput.Close();
        var output = ReadNodeMetadataAsync(process.StandardOutput, process);
        var error = ReadNodeMetadataAsync(process.StandardError, process);
        using var watching = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        var signal = SignalOnStopAsync(process, watching.Token);
        try
        {
            await Task.WhenAll(output, error, process.WaitForExitAsync());
            NativeNodeMetadata += await output + await error;
            return process.ExitCode;
        }
        finally
        {
            watching.Cancel();
            await signal;
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            nodeProcess = null;
        }
    }

    public async Task KillNodeAsync()
    {
        var process = nodeProcess ?? throw new InvalidOperationException("A native node is required.");
        if (process.HasExited) throw new InvalidOperationException("Native node stopped before the interruption.");
        process.Kill(entireProcessTree: true);
        await node!.WaitAsync(TimeSpan.FromSeconds(10));
    }

    public void RestartNode()
    {
        if (nodeBinary is null || node is null || !node.IsCompleted) throw new InvalidOperationException("The previous native node must have exited.");
        node = RunNodeAsync();
    }

    private static async Task<string> ReadNodeMetadataAsync(StreamReader stream, Process process)
    {
        var text = new System.Text.StringBuilder();
        var buffer = new char[2048];
        int read;
        while ((read = await stream.ReadAsync(buffer)) != 0)
        {
            if (text.Length + read > 65536)
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                throw new IOException("Node qualification metadata exceeds its bound.");
            }
            text.Append(buffer, 0, read);
        }
        return text.ToString();
    }

    private static async Task SignalOnStopAsync(Process process, CancellationToken ct)
    {
        try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
        catch (OperationCanceledException) { }
        if (process.HasExited) return;
        var start = new ProcessStartInfo("/usr/bin/kill") { UseShellExecute = false };
        start.ArgumentList.Add("-TERM"); start.ArgumentList.Add(process.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        using var signal = Process.Start(start)!;
        await signal.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
    }
}
