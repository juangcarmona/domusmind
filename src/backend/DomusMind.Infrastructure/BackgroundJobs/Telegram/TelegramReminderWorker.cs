using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public sealed class TelegramReminderWorker(IServiceScopeFactory scopes, IOptions<TelegramOptions> options, TimeProvider clock,
    ILogger<TelegramReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.RemindersEnabled) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30), clock);
        do
        {
            try
            {
                await using var scan = scopes.CreateAsyncScope();
                if (!scan.ServiceProvider.GetRequiredService<ITelegramBotApi>().Enabled) continue;
                var pairings = await scan.ServiceProvider.GetRequiredService<DomusMindDbContext>().Set<TelegramPairingRecord>().AsNoTracking()
                    .Where(x => x.State == "Verified").Select(x => x.Id).ToListAsync(stoppingToken);
                foreach (var pairing in pairings) await RunAsync(pairing, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { logger.LogWarning("The reminders of the family groups could not be read ({Error}).", exception.GetType().Name); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>One group that fails does not stop the reminders of the others.</summary>
    private async Task RunAsync(Guid pairing, CancellationToken ct)
    {
        try
        {
            await using var work = scopes.CreateAsyncScope();
            await work.ServiceProvider.GetRequiredService<TelegramReminders>().RunAsync(pairing, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Only the kind of error: its text could hold family content.
            logger.LogWarning("The reminders of the group {PairingId} could not be published ({Error}).", pairing, exception.GetType().Name);
        }
    }
}
