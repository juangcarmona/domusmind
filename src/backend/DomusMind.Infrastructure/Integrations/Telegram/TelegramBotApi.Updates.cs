using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramBotApi
{
    public async Task<bool> HasWebhookAsync(CancellationToken ct)
    {
        var result = await CallAsync("getWebhookInfo", new { }, ct);
        return Parse(() => !string.IsNullOrEmpty(result.GetProperty("url").GetString()));
    }
    public async Task<JsonElement[]> PollAsync(long offset, CancellationToken ct)
    {
        var result = await CallAsync("getUpdates", new
        { offset, timeout = 25, limit = 100, allowed_updates = new[] { "message", "callback_query", "my_chat_member", "chat_member" } }, ct);
        return Parse(() => result.ValueKind == JsonValueKind.Array && result.GetArrayLength() <= 100
            ? result.EnumerateArray().Select(x => x.Clone()).ToArray()
            : throw new TelegramTransportUnavailableException());
    }
}
