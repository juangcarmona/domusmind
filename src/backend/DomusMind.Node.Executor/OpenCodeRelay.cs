using System.Diagnostics;
using System.Net;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

internal static class OpenCodeRelay
{
    internal static async Task<LocalEngineResult> RunAsync(CancellationToken ct, RepositoryEngineQuestion? preparation = null)
    {
        if (!OperatingSystem.IsLinux() || UnixPeerIdentity.CurrentUserId != 10000) return new(false, null);
        var nonce = Environment.GetEnvironmentVariable("DOMUSMIND_MODEL_NONCE");
        if (nonce is not { Length: 64 } || !nonce.All(char.IsAsciiHexDigit)
            || !uint.TryParse(Environment.GetEnvironmentVariable("DOMUSMIND_LAUNCHER_UID"), NumberStyles.None, CultureInfo.InvariantCulture, out var launcherUid))
            return new(false, null);
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(ct);
        bound.CancelAfter(TimeSpan.FromSeconds(NodeExecutionProtocol.MaximumRuntimeSeconds));
        using var bridge = new OpenCodeBridge(nonce, launcherUid, preparation is null ? 4 : 8);
        Process? process = null;
        Task? broker = null;
        try
        {
            Directory.CreateDirectory("/home/agent/config/opencode");
            bridge.Start();
            await File.WriteAllTextAsync("/home/agent/config/opencode/opencode.json", OpenCodeConfiguration.Create(bridge.Endpoint, preparation), bound.Token);
            broker = bridge.RunAsync(bound.Token);
            var start = StartInfo(nonce);
            foreach (var argument in new[] { "run", "--standalone", "--format", "json", "--title", preparation is null ? "Suricata diagnosis" : "Suricata preparation", "--model",
                         "domusmind/" + NodeExecutionProtocol.ModelAlias, preparation is null ? OpenCodeConfiguration.Prompt : OpenCodeConfiguration.PreparationPrompt }) start.ArgumentList.Add(argument);
            process = Process.Start(start) ?? throw new IOException("Engine did not start.");
            process.StandardInput.Close();
            var output = new OpenCodeOutput();
            var count = new OutputCount();
            await Task.WhenAll(ReadAsync(process.StandardOutput, output, count, bound),
                ReadAsync(process.StandardError, null, count, bound), process.WaitForExitAsync(bound.Token));
            return output.Finish(process.ExitCode, bridge.LastCompletionStopped);
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            return new(false, null, ex is JsonException ? "engine_json_invalid" : ex is OperationCanceledException ? "runtime_cancelled"
                : ex is IOException ? "engine_io_failed" : ex is System.ComponentModel.Win32Exception ? "engine_start_failed" : "engine_protocol_invalid");
        }
        finally
        {
            bound.Cancel();
            bridge.Dispose();
            if (process is not null)
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                process.Dispose();
            }
            if (broker is not null)
            {
                try { await broker; }
                catch (Exception ex) when (ex is OperationCanceledException or HttpListenerException or ObjectDisposedException or InvalidOperationException) { }
            }
        }
    }

    private static ProcessStartInfo StartInfo(string nonce)
    {
        var start = new ProcessStartInfo("/engine/opencode")
        {
            WorkingDirectory = "/evidence", UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            RedirectStandardInput = true, StandardOutputEncoding = new UTF8Encoding(false, true), StandardErrorEncoding = new UTF8Encoding(false, true)
        };
        start.Environment.Clear();
        foreach (var pair in new Dictionary<string, string>
        {
            ["PATH"] = "/usr/local/bin:/usr/bin:/bin", ["HOME"] = "/home/agent", ["XDG_CONFIG_HOME"] = "/home/agent/config",
            ["XDG_DATA_HOME"] = "/home/agent/data", ["XDG_CACHE_HOME"] = "/home/agent/cache", ["TMPDIR"] = "/tmp",
            ["LANG"] = "C.UTF-8", ["NO_COLOR"] = "1", ["CI"] = "1", ["DOMUSMIND_MODEL_NONCE"] = nonce
        }) start.Environment[pair.Key] = pair.Value;
        return start;
    }

    private sealed class OutputCount { internal int Characters; }

    private static async Task ReadAsync(StreamReader stream, OpenCodeOutput? output, OutputCount count, CancellationTokenSource bound)
    {
        try
        {
            await CollectAsync(stream, output, count, bound.Token);
        }
        catch
        {
            bound.Cancel();
            throw;
        }
    }

    private static async Task CollectAsync(StreamReader stream, OpenCodeOutput? output, OutputCount count, CancellationToken ct)
    {
        var chunk = new char[1024];
        var line = new StringBuilder();
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) != 0)
        {
            if (Interlocked.Add(ref count.Characters, read) > 262144) throw new InvalidDataException("Engine output exceeds its bound.");
            if (output is null) continue;
            foreach (var character in chunk.AsSpan(0, read))
            {
                if (character == '\n')
                {
                    if (line.Length > 0) output.Accept(line.ToString());
                    line.Clear();
                }
                else if (character != '\r')
                {
                    if (line.Length >= 65536) throw new InvalidDataException("Engine event exceeds its bound.");
                    line.Append(character);
                }
            }
        }
        if (output is not null && line.Length > 0) output.Accept(line.ToString());
    }
}
