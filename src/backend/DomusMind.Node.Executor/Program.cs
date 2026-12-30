using System.Text.Json;
using DomusMind.Node.Executor;
using DomusMind.Node.Protocol;
using System.Runtime.InteropServices;

if (!OperatingSystem.IsLinux()) return 2;
if (args is ["serve", var configuration])
{
    using var stopping = new CancellationTokenSource();
    using var term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context => { context.Cancel = true; stopping.Cancel(); });
    using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, context => { context.Cancel = true; stopping.Cancel(); });
    try { return await LauncherDaemon.RunAsync(configuration, stopping.Token); }
    catch (OperationCanceledException) when (stopping.IsCancellationRequested) { return 0; }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Net.Sockets.SocketException or OperationCanceledException)
    {
        Console.Error.WriteLine("executor installation is unavailable");
        return 1;
    }
}
if (args is not (["relay"] or ["prepare"])) return 2;
var result = args[0] == "prepare" ? await RepositoryWorker.RunAsync(CancellationToken.None) : await OpenCodeRelay.RunAsync(CancellationToken.None);
Console.WriteLine(JsonSerializer.Serialize(result, LocalExecutionJson.Default.LocalEngineResult));
return result.Succeeded ? 0 : 1;
