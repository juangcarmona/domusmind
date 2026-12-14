using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramIngressPrivacyTests
{
    private static readonly TelegramBotIdentity Bot = new(9000000001, "fixture_bot");
    public static JsonElement Update(string text, object? entities = null, long updateId = 100,
        long sender = 8000000001, bool bot = false, DateTime? sent = null, long chat = -1001234567890)
        => JsonSerializer.SerializeToElement(new { update_id = updateId, message = new { message_id = 20,
            date = new DateTimeOffset(sent ?? DateTime.UtcNow).ToUnixTimeSeconds(),
            chat = new { id = chat, type = "supergroup" }, from = new { id = sender, is_bot = bot }, text,
            entities = entities ?? Array.Empty<object>() } });

    [Fact]
    public void NormalizationDropsOrdinaryBodiesAndClearsAllWireReferencesBeforeDatabaseWork()
    {
        var raw = new[] { Update("private ordinary discussion", updateId: 1), Update("@fixture_bot agenda",
            new[] { new { type = "mention", offset = 0, length = 12 } }, updateId: 2) };
        var batch = TelegramMentionFilter.Normalize(raw, Bot);
        Assert.Null(batch[0].Message); Assert.Equal(1, batch[0].Id);
        Assert.Equal("@fixture_bot agenda", batch[1].Message!.Text);
        Assert.All(raw, x => Assert.Equal(JsonValueKind.Undefined, x.ValueKind));
        var malformed = new[] { JsonSerializer.SerializeToElement(new { text = "private malformed body" }) };
        Assert.Throws<TelegramTransportUnavailableException>(() => TelegramMentionFilter.Normalize(malformed, Bot));
        Assert.All(malformed, x => Assert.Equal(JsonValueKind.Undefined, x.ValueKind));
    }

    [Fact]
    public void ActualMiddleMentionUsesUtf16AndCopiesOnlyOriginalText()
    {
        var update = Update("😀 hoy @FIXTURE_BOT agenda", new[] { new { type = "mention", offset = 7, length = 12 } });
        var value = Assert.IsType<TelegramOriginalText>(TelegramMentionFilter.Read(update, Bot));
        Assert.True(value.IsMention); Assert.Equal("😀 hoy @FIXTURE_BOT agenda", value.Text);
        Assert.Equal(20, value.MessageId);
    }

    [Theory]
    [InlineData("ordinary family conversation", "mention", 0, 0)]
    [InlineData("@fixture_bot agenda", "mention", 1, 12)]
    [InlineData("@another_bot agenda", "mention", 0, 12)]
    [InlineData("@fixture_bot agenda", "bot_command", 0, 12)]
    [InlineData("@fixture_bot agenda", "mention", -1, 12)]
    [InlineData("@fixture_bot agenda", "mention", 0, 1000000)]
    public void TextAloneOtherBotsCommandsAndInvalidRangesDoNotQualify(string text, string type, int offset, int length)
        => Assert.Null(TelegramMentionFilter.Read(Update(text, new[] { new { type, offset, length } }), Bot));

    [Theory]
    [InlineData("code")]
    [InlineData("pre")]
    [InlineData("blockquote")]
    [InlineData("expandable_blockquote")]
    public void QuotedAndCodeMentionsNeverGrantAnInvocation(string excluded)
        => Assert.Null(TelegramMentionFilter.Read(Update("@fixture_bot agenda", new[] {
            new { type = "mention", offset = 0, length = 12 }, new { type = excluded, offset = 0, length = 19 } }), Bot));

    [Theory]
    [InlineData("sender_chat")]
    [InlineData("forward_origin")]
    [InlineData("forward_from")]
    [InlineData("edit_date")]
    [InlineData("photo")]
    [InlineData("via_bot")]
    public void AnonymousForwardedEditedAndMediaMessagesAreRejected(string property)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(Update("@fixture_bot agenda",
            new[] { new { type = "mention", offset = 0, length = 12 } }).GetRawText())!;
        node["message"]![property] = new System.Text.Json.Nodes.JsonObject();
        Assert.Null(TelegramMentionFilter.Read(JsonSerializer.SerializeToElement(node), Bot));
    }

    [Fact]
    public void RepliesNeverImportQuotedContentAndBotsNeverQualify()
    {
        var entities = new[] { new { type = "mention", offset = 0, length = 12 } };
        Assert.Null(TelegramMentionFilter.Read(Update("@fixture_bot agenda", entities, bot: true), Bot));
        var node = System.Text.Json.Nodes.JsonNode.Parse(Update("@fixture_bot agenda", entities).GetRawText())!;
        node["message"]!["reply_to_message"] = new System.Text.Json.Nodes.JsonObject { ["text"] = "private foreign body" };
        node["message"]!["quote"] = new System.Text.Json.Nodes.JsonObject { ["text"] = "private quote" };
        var value = TelegramMentionFilter.Read(JsonSerializer.SerializeToElement(node), Bot)!;
        Assert.Equal("@fixture_bot agenda", value.Text);
        Assert.Null(TelegramMentionFilter.Read(Update("only replying"), Bot));
    }

    [Fact]
    public void NumericTextMentionAndBoundedOriginalIdentityControlAreSupported()
    {
        var value = TelegramMentionFilter.Read(Update("bot agenda", new[] {
            new { type = "text_mention", offset = 0, length = 3, user = new { id = Bot.Id } } }), Bot);
        Assert.True(value!.IsMention);
        var nonce = new string('A', 43);
        var proof = TelegramMentionFilter.Read(Update("/link@fixture_bot " + nonce), Bot);
        Assert.Equal(nonce, proof!.Nonce); Assert.False(proof.IsMention);
        Assert.Null(TelegramMentionFilter.Read(Update("/link@another_bot " + nonce), Bot));
        Assert.Null(TelegramMentionFilter.Read(Update("/link@fixture_bot " + nonce + " other text"), Bot));
    }

    [Fact]
    public void CiphertextIsBoundToExecutionPurposeExpiryAndProcessAndCanBeDestroyed()
    {
        var clock = new AdjustableTelegramClock();
        using var bodies = new TelegramTransientBodies(clock);
        var id = Guid.NewGuid(); var expiry = clock.Now.UtcDateTime.AddHours(24);
        var bytes = bodies.Protect(id, "input", "eligible private question", expiry);
        Assert.DoesNotContain("eligible private question", System.Text.Encoding.UTF8.GetString(bytes));
        Assert.Equal("eligible private question", bodies.Read(id, "input", bytes, expiry));
        Assert.Null(bodies.Read(Guid.NewGuid(), "input", bytes, expiry));
        Assert.Null(bodies.Read(id, "result", bytes, expiry));
        var tampered = bytes.ToArray(); tampered[^1] ^= 1;
        Assert.Null(bodies.Read(id, "input", tampered, expiry));
        using var restarted = new TelegramTransientBodies(clock);
        Assert.Null(restarted.Read(id, "input", bytes, expiry));
        bodies.Forget(id); Assert.Null(bodies.Read(id, "input", bytes, expiry));
        var expiredId = Guid.NewGuid(); var expired = bodies.Protect(expiredId, "input", "question", expiry);
        clock.Now = new DateTimeOffset(expiry);
        Assert.Null(bodies.Read(expiredId, "input", expired, expiry));
    }
}
