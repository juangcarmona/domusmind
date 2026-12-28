using System.Text.Json;

namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface ITelegramUpdates
{
    Task<bool> HasWebhookAsync(CancellationToken ct);
    Task<JsonElement[]> PollAsync(long offset, CancellationToken ct);
}

public sealed class TelegramConsumerConflictException() : Exception("Telegram receiver conflict.");
