using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public sealed class TelegramAnswerWorker(IServiceScopeFactory scopes, TelegramProcessIdentity process,
    TimeProvider clock, ILogger<TelegramAnswerWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2), clock);
        Task import = Task.CompletedTask;
        Task owl = Task.CompletedTask;
        do
        {
            if (import.IsCompleted) import = ProcessDocumentAsync(stoppingToken);
            if (owl.IsCompleted) owl = AcknowledgeOwlAsync(stoppingToken);
            try
            {
                await using var scan = scopes.CreateAsyncScope();
                if (!scan.ServiceProvider.GetRequiredService<ITelegramBotApi>().Enabled) continue;
                var db = scan.ServiceProvider.GetRequiredService<DomusMindDbContext>();
                var ids = await db.Set<TelegramExecutionRecord>().AsNoTracking().Where(x => x.ProcessOwnerId == process.Id
                    && (x.State == "Accepted" || x.State == "Produced")).OrderBy(x => x.ReceivedAtUtc)
                    .Select(x => x.Id).Take(5).ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    await using var work = scopes.CreateAsyncScope();
                    try
                    {
                        await work.ServiceProvider.GetRequiredService<TelegramAnswerExecution>().ProduceAsync(id, stoppingToken);
                        await work.ServiceProvider.GetRequiredService<TelegramResultDelivery>().DeliverAsync(id, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (Exception)
                    {
                        await work.ServiceProvider.GetRequiredService<TelegramExecutionFinalizer>()
                            .CloseAsync(id, "Failed", "processing_interrupted", stoppingToken);
                        logger.LogWarning("Telegram execution closed after a processing failure.");
                    }
                }
                await scan.ServiceProvider.GetRequiredService<TelegramKeyboardRetirement>().RetireOneAsync(stoppingToken);

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning("Telegram answer worker could not complete its bounded sweep."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
        await Task.WhenAll(import, owl);
    }

    private async Task AcknowledgeOwlAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            if (scope.ServiceProvider.GetService<TelegramOwlReceipts>() is { Enabled: true } receipts)
                await receipts.ReconcileAsync(null, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception) { logger.LogWarning("Telegram Owl receipt reconciliation was interrupted."); }
    }

    private async Task ProcessDocumentAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            if (scope.ServiceProvider.GetService<TelegramDocumentImportDelivery>() is { } delivery)
                await delivery.ProcessOneAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception) { logger.LogWarning("Telegram document import processing was interrupted."); }
    }
}
