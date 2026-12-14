using System.Globalization;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramSetupHints(IOptions<TelegramOptions> options) : ITelegramSetupHints
{
    public string? SuggestedChatId => long.TryParse(options.Value.SuggestedChatId, NumberStyles.AllowLeadingSign,
        CultureInfo.InvariantCulture, out var id) && id < 0 ? id.ToString(CultureInfo.InvariantCulture) : null;
}
