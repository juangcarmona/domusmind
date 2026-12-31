using System.Text;

namespace DomusMind.Application.Features.Chats.Telegram;

public static class TelegramFamilyIntentParser
{
    public static bool BoundedText(string? value, int bytes) => !string.IsNullOrWhiteSpace(value)
        && Encoding.UTF8.GetByteCount(value) <= bytes && !value.Any(char.IsControl);
}
