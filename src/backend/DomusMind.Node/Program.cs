using System.Runtime.InteropServices;
using DomusMind.Node.Hosting;

// Ctrl+C and the SIGTERM that systemd sends on stop both end the loop cleanly. The source lives as long as the process.
var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
{
    context.Cancel = true;
    stop.Cancel();
});

return await NodeHost.RunAsync(args, Console.Out, Console.Error, stop.Token);
