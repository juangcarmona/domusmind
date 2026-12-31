using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public sealed class TelegramPublicationWorker(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<TelegramPublicationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30), clock);
        do
        {
            try
            {
                await using var scan = scopes.CreateAsyncScope();
                if (!scan.ServiceProvider.GetRequiredService<ITelegramBotApi>().Enabled) continue;
                var db = scan.ServiceProvider.GetRequiredService<DomusMindDbContext>();
                var ids = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().Where(x => x.State == "Enabled")
                    .OrderBy(x => x.LastScanAtUtc).Select(x => x.Id).Take(100).ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    await using var work = scopes.CreateAsyncScope();
                    await work.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(id, stoppingToken);
                }
                await using var notices = scopes.CreateAsyncScope();
                await notices.ServiceProvider.GetRequiredService<TelegramSummaryNotices>().DeliverAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning("Telegram publications could not complete their bounded sweep."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
