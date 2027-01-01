using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramBotApi
{
    public async Task<long> CreatePrivateTopicAsync(long chatId, CancellationToken ct)
    {
        if (chatId <= 0)
            throw new TelegramTransportUnavailableException();

        var identity = await GetMeAsync(ct);
        if (!identity.HasPrivateTopics)
            throw new TelegramTransportUnavailableException();

        var result = await CallAsync("createForumTopic", new { chat_id = TelegramNumber(chatId), name = "DomusMind" }, ct);
        return Parse(() => result.GetProperty("message_thread_id").GetInt64() is > 0 and var thread
            ? thread : throw new TelegramTransportUnavailableException());
    }
}
