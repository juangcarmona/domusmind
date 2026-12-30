using DomusMind.Modules.Family.Contracts;
using Microsoft.Extensions.DependencyInjection;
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
        await using var scope = fixture.Services.CreateAsyncScope();
        var memory = new TelegramConversationMemory(reopened, fixture.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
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

    [TelegramPostgreSqlFact]
    public async Task NoticeUsesTheHouseholdsCurrentLanguage()
    {
        await using var fixture = await TelegramDatabaseFixture.CreateAsync();
        await fixture.Pair();
        Guid pairingId;
        await using (var seed = fixture.Open())
        {
            pairingId = (await seed.Set<TelegramPairingRecord>().SingleAsync()).Id;
            var family = await seed.Families.SingleAsync();
            family.UpdateSettings(family.Name, "de", family.FirstDayOfWeek, family.DateFormatPreference,
                fixture.Clock.Now.UtcDateTime, family.TimeZoneId);
            await seed.SaveFamiliesAsync();
        }
        await using var scope = fixture.Services.CreateAsyncScope();
        await using var db = fixture.Open();
        var memory = new TelegramConversationMemory(db, fixture.Clock, scope.ServiceProvider.GetRequiredService<IHouseholdReader>());
        var execution = new TelegramExecutionRecord
        {
            PairingId = pairingId, PairingGeneration = 1, FamilyId = fixture.FamilyId, ChatId = TelegramDatabaseFixture.ChatId,
        };

        Assert.NotNull(await memory.AnnounceAsync(execution, fixture.Messages, default));
        Assert.Contains("die letzten 100 Textnachrichten", Assert.Single(fixture.Messages.Sent).Text);
    }

    [Theory]
    [InlineData("de", "die letzten 100 Textnachrichten", "Das frühere Angebot", "Ich konnte diese Aktion")]
    [InlineData("en", "last 100 text messages", "The earlier offer", "I couldn’t prepare")]
    [InlineData("es", "últimos 100 mensajes de texto", "La propuesta anterior", "No pude preparar")]
    [InlineData("fr", "100 derniers messages texte", "La proposition précédente", "Je n’ai pas pu préparer")]
    [InlineData("it", "ultimi 100 messaggi di testo", "La proposta precedente", "Non ho potuto preparare")]
    [InlineData("ja", "直近 100 件のテキストメッセージ", "前の提案", "この操作を準備")]
    [InlineData("zh", "最近的 100 条文本消息", "先前的提议", "无法准备")]
    public void RetentionNoticeAndOfferRefusalsUseEachSupportedLanguage(
        string language, string notice, string replacedOffer, string cannotPrepare)
    {
        var copy = TelegramConversationText.In(language);
        Assert.Contains(notice, copy.RetentionNotice);
        Assert.StartsWith(replacedOffer, copy.ReplacedOfferUnavailable);
        Assert.StartsWith(cannotPrepare, copy.ActionUnavailable);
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
