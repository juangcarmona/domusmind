using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.BackgroundJobs.Telegram;

public sealed class TelegramIngressWorker(IServiceScopeFactory scopes, TimeProvider clock, TelegramProcessIdentity process,
    ILogger<TelegramIngressWorker> logger) : BackgroundService
{
    private readonly Guid _owner = process.Id;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            long botId = 0, epoch = 0;
            using var owned = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            Task heartbeat = Task.CompletedTask;
            try
            {
                await using var initial = scopes.CreateAsyncScope();
                var bot = initial.ServiceProvider.GetRequiredService<ITelegramBotApi>();
                if (!bot.Enabled) { await Task.Delay(TimeSpan.FromSeconds(10), clock, stoppingToken); continue; }
                var identity = await bot.GetMeAsync(stoppingToken); botId = identity.Id;
                var lease = await initial.ServiceProvider.GetRequiredService<TelegramStreamStore>().AcquireAsync(botId, _owner, stoppingToken);
                if (lease is null) { await Task.Delay(TimeSpan.FromSeconds(10), clock, stoppingToken); continue; }
                epoch = lease.Epoch;
                await TelegramExecutionRetention.RecoverAsync(initial.ServiceProvider.GetRequiredService<DomusMindDbContext>(),
                    initial.ServiceProvider.GetRequiredService<ITelegramTransientBodies>(), botId, epoch, stoppingToken);
                heartbeat = RenewAsync(botId, epoch, owned);
                var offset = lease.NextOffset;
                while (!owned.IsCancellationRequested)
                {
                    await using var poll = scopes.CreateAsyncScope();
                    var api = poll.ServiceProvider.GetRequiredService<ITelegramBotApi>();
                    if (!api.Enabled) throw new TelegramTransportUnavailableException();
                    identity = await api.GetMeAsync(owned.Token);
                    if (identity.Id != botId) throw new TelegramConsumerConflictException();
                    var updates = poll.ServiceProvider.GetRequiredService<ITelegramUpdates>();
                    if (await updates.HasWebhookAsync(owned.Token)) throw new TelegramConsumerConflictException();
                    var import = poll.ServiceProvider.GetService<TelegramDocumentImports>();
                    var batch = TelegramConversationIngress.Normalize(await updates.PollAsync(offset, owned.Token), identity,
                        allowPdfImports: import?.Enabled == true, allowPdfHelp: true);
                    offset = await poll.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>()
                        .ProcessAsync(identity, _owner, epoch, batch, owned.Token);
                    if (batch.Count < 100)
                        await poll.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
                            .RevalidateAsync(botId, _owner, epoch, owned.Token);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                var reason = error is TelegramConsumerConflictException ? "receiver_conflict"
                    : error is TelegramLeaseLostException || owned.IsCancellationRequested ? "receiver_lease_lost" : "receiver_unavailable";
                logger.LogWarning("Telegram receiver paused ({Category}).", reason);
                if (botId > 0 && epoch > 0)
                {
                    try
                    {
                        await using var fault = scopes.CreateAsyncScope();
                        await fault.ServiceProvider.GetRequiredService<TelegramStreamStore>().FaultAsync(botId, _owner, epoch, reason, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                    catch (Exception) { logger.LogWarning("Telegram receiver could not persist its paused state."); }
                }
                // A competing receiver/webhook requires operator action; never fight it in a retry loop.
                if (error is TelegramConsumerConflictException) return;
            }
            finally
            {
                await owned.CancelAsync();
                try { await heartbeat; } catch (OperationCanceledException) { }
            }
            await Task.Delay(TimeSpan.FromSeconds(15), clock, stoppingToken);
        }
    }

    private async Task RenewAsync(long botId, long epoch, CancellationTokenSource owned)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10), clock);
        try
        {
            while (await timer.WaitForNextTickAsync(owned.Token))
            {
                await using var scope = scopes.CreateAsyncScope();
                if (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                    .RenewAsync(botId, _owner, epoch, owned.Token) != 1) { await owned.CancelAsync(); return; }
            }
        }
        catch (OperationCanceledException) when (owned.IsCancellationRequested) { }
        catch (Exception) { await owned.CancelAsync(); }
    }
}
