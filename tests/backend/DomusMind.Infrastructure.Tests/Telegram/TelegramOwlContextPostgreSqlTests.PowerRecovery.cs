using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramOwlContextPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task AgendaAndTheCompleteTwoListConversationWorkAfterSixHoursOfflineWithoutNewSetup()
    {
        await using var scenario = await TelegramOwlTranscript.OpenAsync(new LoseFirstOwlAcknowledgement(new RecordedOwl()));
        var f = scenario.Answers.Fixture;
        await using var db = f.Open();
        // This scenario starts with an explicitly unexpired read grant across the outage.
        await db.Set<TelegramReadGrantRecord>().ExecuteUpdateAsync(s =>
            s.SetProperty(x => x.ExpiresAtUtc, f.Clock.Now.UtcDateTime.AddDays(1)));
        var before = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        f.Clock.Now = f.Clock.Now.AddHours(6);
        await using var scope = f.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        var lease = (await store.AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        f.Stream.Snapshot = new(true, lease.Epoch);
        var resumed = new TelegramAnswerHarness(f, lease);
        await resumed.Process([]);
        await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, lease.OwnerId, lease.Epoch, default);
        var after = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal("Verified", after.State); Assert.Equal(before.Generation, after.Generation);
        Assert.Equal(before.AttestedAtUtc, after.AttestedAtUtc);
        var result = await TelegramOwlTranscript.CompleteAsync(new ShoppingScenario(resumed));
        Assert.NotNull(result);
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM inbox.inbox_items").SingleAsync());
    }
}
