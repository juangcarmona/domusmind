using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>One scheduler pass: create due occurrences, run the pending ones, finish the running ones. Safe to run in several processes at once.</summary>
internal sealed class TriggerEngine(OccurrenceScanner scanner, OccurrenceRunner runner, OccurrenceCompletion completion, MissedTriggerNotices missedNotices, AgendaAssignmentRuns assignments)
{
    public async Task TickAsync(CancellationToken cancellationToken)
    {
        await scanner.ScanAsync(cancellationToken);
        await runner.RunPendingAsync(cancellationToken);
        await completion.CompleteRunningAsync(cancellationToken);
        await completion.SettleStaleClaimsAsync(cancellationToken);
        await assignments.DeliverAsync(cancellationToken);
        await missedNotices.DeliverAsync(cancellationToken);
    }
}

/// <summary>Runs <see cref="TriggerEngine"/> on a timer. A failed pass is logged and tried again; the occurrences it left are durable.</summary>
internal sealed class TriggerScheduler(IServiceScopeFactory scopes, IOptions<TriggerOptions> options, TimeProvider clock, ILogger<TriggerScheduler> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.TickInterval, clock);
        try
        {
            do
            {
                await TickOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task TickOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<TriggerEngine>().TickAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "The trigger scheduler pass failed; it will run again.");
        }
    }
}
