using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramPrivateTopicTests
{
    [Theory]
    [InlineData(true, true, "private", 15, 15, 8, true)]
    [InlineData(false, true, "private", 15, 15, 8, false)]
    [InlineData(true, false, "private", 15, 15, 8, false)]
    [InlineData(true, true, "private", 15, 25, 8, false)]
    [InlineData(true, true, "private", 15, 15, null, false)]
    [InlineData(true, true, "supergroup", -15, 15, 8, false)]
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

        var result = Assert.Single(TelegramMentionFilter.Normalize([update], new TelegramBotIdentity(42, "fixture_bot", qualified),
            allowPrivateTopics: enabled));
        Assert.Null(result.Message);
        if (!accepted)
        {
            Assert.Null(result.PrivateTopic);
            return;
        }

        Assert.NotNull(result.PrivateTopic);
        Assert.Equal(chat, result.PrivateTopic.ChatId);
        Assert.Equal(sender, result.PrivateTopic.SenderId);
        Assert.Equal(thread, result.PrivateTopic.ThreadId);
        Assert.Equal("Did Gema reply?", result.PrivateTopic.Text);
    }
}
