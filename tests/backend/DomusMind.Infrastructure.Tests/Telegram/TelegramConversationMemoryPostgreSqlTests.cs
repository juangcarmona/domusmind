using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence.Configurations.Chats;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramConversationMemoryPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task HistoryFollowsTheBindingAndConversationAcrossFreshDatabaseContexts()
    {
        await using var fixture = await TelegramDatabaseFixture.CreateAsync();
        await fixture.Pair();
        var otherBinding = Guid.NewGuid();
        var requester = Guid.NewGuid();
        var now = fixture.Clock.Now.UtcDateTime;
        Guid pairingId;
        Guid otherPairingId;
        await using (var seed = fixture.Open())
        {
            var pairing = await seed.Set<TelegramPairingRecord>().SingleAsync();
            pairingId = pairing.Id;
            otherPairingId = Guid.NewGuid();
            seed.Set<TelegramPairingRecord>().Add(new()
            {
                Id = otherPairingId, BotId = pairing.BotId, FamilyId = Guid.NewGuid(),
                ChatId = pairing.ChatId - 1, BotUsername = pairing.BotUsername, CreatedAtUtc = now,
            });
            seed.AddRange(
                Turn(pairingId, requester, "plan de Juan"),
                Turn(pairingId, otherBinding, "plan de Ana"),
                Turn(otherPairingId, requester, "plan del otro grupo"));
            seed.AddRange(
                new TelegramRecentMessage { PairingId = pairingId, Generation = 1, MessageId = 5, SentAtUtc = now, Body = "grupo uno" },
                new TelegramRecentMessage { PairingId = otherPairingId, Generation = 1, MessageId = 5, SentAtUtc = now, Body = "grupo dos" });
            await seed.SaveChangesAsync();
        }

        await using var reopened = fixture.Open();
        var memory = new TelegramConversationMemory(reopened, fixture.Clock);
        var request = new TelegramExecutionRecord
        {
            PairingId = pairingId, PairingGeneration = 1, BindingId = requester, BindingRevision = 1,
            ReplyToMessageId = 10, StreamEpoch = 2,
        };
        Assert.Equal("plan de Juan", Assert.Single((await memory.HistoryAsync(request, default)).Turns).Request);
        Assert.Equal("grupo uno", Assert.Single(await memory.RecentAsync(request, null, default)).Text);
        request.BindingId = otherBinding;
        Assert.Equal("plan de Ana", Assert.Single((await memory.HistoryAsync(request, default)).Turns).Request);
        request.PairingGeneration++;
        Assert.Empty((await memory.HistoryAsync(request, default)).Turns);
        Assert.Empty(await memory.RecentAsync(request, null, default));

        await reopened.Set<TelegramPairingRecord>().Where(x => x.Id == pairingId)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, "Revoked"));
        Assert.Empty(await reopened.Set<TelegramConversationTurn>().Where(x => x.PairingId == pairingId).ToListAsync());
        Assert.Empty(await reopened.Set<TelegramRecentMessage>().Where(x => x.PairingId == pairingId).ToListAsync());
        Assert.Equal(otherPairingId, (await reopened.Set<TelegramConversationTurn>().SingleAsync()).PairingId);

        TelegramConversationTurn Turn(Guid pairing, Guid binding, string text) => new()
        {
            ExecutionId = Guid.NewGuid(), PairingId = pairing, Generation = 1, BindingId = binding,
            BindingRevision = 1, MessageId = 6, SentAtUtc = now, Request = text, Answer = "¿A qué hora?",
        };
    }

    [Fact]
    public void BoldIsRenderedAsTelegramEntitiesWithUtf16Offsets()
    {
        var rendered = TelegramInteractiveText.Parse("🍇 **31 de diciembre** <b>literal</b> \\**escaped**");
        Assert.Equal("🍇 31 de diciembre <b>literal</b> \\**escaped**", rendered.Text);
        var span = Assert.Single(rendered.Bold);
        Assert.Equal(3, span.Offset);
        Assert.Equal("31 de diciembre", rendered.Text.Substring(span.Offset, span.Length));
    }
}
