using DomusMind.Modules.Knowledge.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Knowledge.Removal;

/// <summary>
/// Reconciles the module with the removal ledger when the core starts (and purges expired memory), before the host serves requests (ADR-0027 decision 4).
/// If the ledger cannot be read the host still starts; reads stay closed and the operator is told, and the gate retries on each read.
/// </summary>
internal sealed partial class RemovalGuard(IServiceScopeFactory scopes, ILogger<RemovalGuard> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var open = await scope.ServiceProvider.GetRequiredService<RemovalReconciler>().ReconcileAsync(full: true, cancellationToken);
            if (open) LogReconciled(logger);
            await scope.ServiceProvider.GetRequiredService<MemoryEntries>().PurgeExpiredAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            LogReconcileFailed(logger, exception);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(EventId = 4806, Level = LogLevel.Information, Message = "Knowledge reconciled with the removal ledger; reads are open.")]
    private static partial void LogReconciled(ILogger logger);

    [LoggerMessage(EventId = 4807, Level = LogLevel.Critical,
        Message = "Knowledge could not reconcile with the removal ledger at start; reads stay closed. Operator action: check the knowledge and removals databases.")]
    private static partial void LogReconcileFailed(ILogger logger, Exception exception);
}
