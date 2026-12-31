using System.Diagnostics;

namespace DomusMind.Node.Actions;

/// <summary>Real unit control: runs systemctl as a fixed process start, never through a shell. Polkit limits it a second time.</summary>
public sealed class SystemctlUnitControl(string executable = "/usr/bin/systemctl", TimeSpan? timeout = null) : IUnitControl
{
    private readonly TimeSpan _timeout = timeout ?? TimeSpan.FromSeconds(60);

    public async Task<UnitState?> GetStateAsync(string unit, CancellationToken cancellationToken)
    {
        var (exitCode, output) = await RunAsync(SystemctlCommand.Show(unit), cancellationToken);
        return exitCode == 0 ? SystemctlCommand.ParseState(output) : null;
    }

    public async Task<bool> RestartAsync(string unit, CancellationToken cancellationToken)
    {
        var (exitCode, _) = await RunAsync(SystemctlCommand.Restart(unit), cancellationToken);
        return exitCode == 0;
    }

    public async Task<bool> RunAsync(string unit, TimeSpan limit, CancellationToken cancellationToken)
    {
        var (exitCode, _) = await RunAsync(SystemctlCommand.Start(unit), cancellationToken, limit);
        return exitCode == 0;
    }

    private async Task<(int ExitCode, string Output)> RunAsync(string[] arguments, CancellationToken cancellationToken, TimeSpan? longer = null)
    {
        using var process = Process.Start(SystemctlCommand.StartInfo(executable, arguments))
            ?? throw new InvalidOperationException("systemctl did not start.");
        process.StandardInput.Close();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(longer ?? _timeout);
        try
        {
            var output = await process.StandardOutput.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token);
            return (process.ExitCode, output);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("systemctl did not finish in time.");
        }
    }
}
