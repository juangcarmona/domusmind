using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramReceiverConflictTests
{
    [TelegramPostgreSqlFact]
    public async Task CompetingConsumerPausesAndStopsWithoutRetryingOrTakingOver()
        => await AssertStopped(false);
    [TelegramPostgreSqlFact]
    public async Task ExistingWebhookPausesWithoutPollingDeletingOrDroppingPendingUpdates()
        => await AssertStopped(true);

    private static async Task AssertStopped(bool webhook)
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await f.Pair();
        f.Updates.Webhook = webhook;
        using var worker = new TelegramIngressWorker(f.Services.GetRequiredService<IServiceScopeFactory>(),
            f.Clock, new DomusMind.Infrastructure.Integrations.Telegram.TelegramProcessIdentity(), NullLogger<TelegramIngressWorker>.Instance);
        await worker.StartAsync(default);
        await worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
        Assert.Equal(webhook ? 0 : 1, f.Updates.Polls);
        Assert.Equal(1, f.Updates.WebhookChecks);
        await using var db = f.Open();
        var stream = await db.Set<TelegramStreamRecord>().SingleAsync();
        Assert.False(stream.IsContinuous); Assert.Equal("receiver_conflict", stream.Fault);
        Assert.Equal(0, stream.NextOffset);
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        Assert.Equal("Paused", pairing.State); Assert.Equal("receiver_conflict", pairing.Reason);
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
    }
}

internal sealed class FakeTelegramUpdates : ITelegramUpdates
{
    public bool Webhook { get; set; }
    public int Polls { get; private set; }
    public int WebhookChecks { get; private set; }
    public Task<bool> HasWebhookAsync(CancellationToken ct) { WebhookChecks++; return Task.FromResult(Webhook); }
    public Task<JsonElement[]> PollAsync(long offset, CancellationToken ct)
    { Polls++; throw new TelegramConsumerConflictException(); }
}
