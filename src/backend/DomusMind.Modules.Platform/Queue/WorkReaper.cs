using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Queue;

/// <summary>Runs <see cref="WorkQueue.ReapAsync"/> on a timer: expires items past their deadline and recovers lost leases.</summary>
internal sealed class WorkReaper(IServiceScopeFactory scopes, IOptions<WorkQueueOptions> options, ILogger<WorkReaper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.ReaperInterval);
        try
        {
            do
            {
                await ReapOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ReapOnceAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<WorkQueue>().ReapAsync(ct);
            if (result.Expired + result.Requeued + result.LeaseLost > 0)
                logger.LogInformation(
                    "Platform reaper: {Expired} expired, {Requeued} requeued, {LeaseLost} lease lost.",
                    result.Expired, result.Requeued, result.LeaseLost);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The platform reaper pass failed; it will run again.");
        }
    }
}
