using System.Globalization;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramSetupHints(IOptions<TelegramOptions> options) : ITelegramSetupHints
{
    public string? SuggestedChatId => long.TryParse(options.Value.SuggestedChatId, NumberStyles.AllowLeadingSign,
        CultureInfo.InvariantCulture, out var id) && id < 0 ? id.ToString(CultureInfo.InvariantCulture) : null;

    // Zero means none. A restart forgets it, and the manager can then add the bot again or write the identifier.
    private long _recentGroup;

    public long? RecentGroup => Interlocked.Read(ref _recentGroup) is var group and < 0 ? group : null;

    public void ObserveGroup(long chatId)
    {
        if (chatId < 0) Interlocked.Exchange(ref _recentGroup, chatId);
    }
}
