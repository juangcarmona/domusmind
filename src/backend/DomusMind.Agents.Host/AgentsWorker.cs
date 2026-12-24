namespace DomusMind.Agents.Host;

/// <summary>Placeholder until the claim loop is written: it waits for shutdown and claims nothing.</summary>
internal sealed class AgentsWorker : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.Delay(Timeout.Infinite, stoppingToken);
}
