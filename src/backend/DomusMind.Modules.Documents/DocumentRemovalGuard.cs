using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Modules.Documents;

/// <summary>
/// Reconciles the module with the removal ledger when the core starts, before the host serves requests (ADR-0027 decision 4),
/// then applies new records while running. If the ledger cannot be read the host still starts; reads stay closed, the operator is told
/// and the next pass retries with the whole ledger.
/// </summary>
internal sealed partial class DocumentRemovalGuard(IServiceScopeFactory scopes, DocumentRemovalState state, TimeProvider clock,
    ILogger<DocumentRemovalGuard> logger) : IHostedService
{
    private CancellationTokenSource? _stop;
    private Task? _loop;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (await PassAsync(full: true, cancellationToken)) LogReconciled(logger);
        _stop = new CancellationTokenSource();
        _loop = Task.Run(() => RunAsync(_stop.Token), CancellationToken.None);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_stop is null || _loop is null) return;
        await _stop.CancelAsync();
        try { await _loop.WaitAsync(cancellationToken); }
        catch (OperationCanceledException) { }
    }

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15), clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken)) await PassAsync(full: !state.IsOpen, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task<bool> PassAsync(bool full, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<DocumentRemovalReconciler>().ReconcileAsync(full, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception failure)
        {
            state.Close();
            LogReconcileFailed(logger, failure);
            return false;
        }
    }

    [LoggerMessage(EventId = 4904, Level = LogLevel.Information, Message = "Documents reconciled with the removal ledger; reads are open.")]
    private static partial void LogReconciled(ILogger logger);

    [LoggerMessage(EventId = 4905, Level = LogLevel.Critical,
        Message = "Documents could not reconcile with the removal ledger; reads stay closed. Operator action: check the removals and documents databases.")]
    private static partial void LogReconcileFailed(ILogger logger, Exception exception);
}
