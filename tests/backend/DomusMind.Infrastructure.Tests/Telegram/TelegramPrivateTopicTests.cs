using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramPrivateTopicTests
{
    [Theory]
    [InlineData(true, true, "private", 15, 15, 8L, true)]
    [InlineData(false, true, "private", 15, 15, 8L, false)]
    [InlineData(true, false, "private", 15, 15, 8L, false)]
    [InlineData(true, true, "private", 15, 25, 8L, false)]
    [InlineData(true, true, "private", 15, 15, null, false)]
    [InlineData(true, true, "supergroup", -15, 15, 8L, false)]
    public void Normalizes_only_original_text_in_an_enabled_private_topic(
        bool qualified, bool enabled, string chatType, long chat, long sender, long? thread, bool accepted)
    {
        var update = JsonSerializer.SerializeToElement(new
        {
            update_id = 90,
            message = new
            {
                chat = new { type = chatType, id = chat },
                from = new { id = sender, is_bot = false },
                message_id = 21,
                message_thread_id = thread,
                date = 1800000000,
                is_topic_message = true,
                text = "Did Gema reply?",
            },
        });

        var bot = new TelegramBotIdentity(42, "fixture_bot", qualified);
        Assert.Null(Assert.Single(TelegramMentionFilter.Normalize([update], bot)).Message);
        var result = TelegramPrivateTopicInput.Read(update, bot, enabled);
        if (!accepted)
        {
            Assert.Null(result);
            return;
        }

        Assert.NotNull(result);
        Assert.Equal(chat, result.ChatId);
        Assert.Equal(sender, result.SenderId);
        Assert.Equal(thread, result.ThreadId);
        Assert.Equal("Did Gema reply?", result.Text);
    }
}
