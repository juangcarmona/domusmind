namespace DomusMind.Application.Features.Chats.Telegram;

public enum TelegramDirectCommand { Today, Tomorrow, Lists }

public static class TelegramDirectCommands
{
    public static TelegramDirectCommand? Parse(string text, string username)
    {
        if (text.EndsWith("@" + username, StringComparison.OrdinalIgnoreCase))
            text = text[..^(username.Length + 1)];
        return text switch
        {
            "/today" => TelegramDirectCommand.Today,
            "/tomorrow" => TelegramDirectCommand.Tomorrow,
            "/lists" => TelegramDirectCommand.Lists,
            _ => null,
        };
    }

    public static string Capability(TelegramDirectCommand command) =>
        command == TelegramDirectCommand.Lists ? "Lists" : "Agenda";
}
