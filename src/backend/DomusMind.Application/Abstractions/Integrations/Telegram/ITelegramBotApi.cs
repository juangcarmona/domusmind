namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface ITelegramBotApi
{
    bool Enabled { get; }
    Task<TelegramBotIdentity> GetMeAsync(CancellationToken ct);
    Task<TelegramChatIdentity> GetChatAsync(long chatId, CancellationToken ct);
    Task<int> GetMemberCountAsync(long chatId, CancellationToken ct);
    Task<TelegramChatMember> GetMemberAsync(long chatId, long userId, CancellationToken ct);
}

public sealed record TelegramBotIdentity(long Id, string Username, bool HasPrivateTopics = false);
public sealed record TelegramChatIdentity(long Id, string Type, string Title,
    bool IsPublic, bool IsForum, bool HasLinkedChat, bool HasLocation = false)
{
    public bool IsClosedGroup => Id < 0 && (Type is "group" or "supergroup")
        && !IsPublic && !IsForum && !HasLinkedChat && !HasLocation;
}

public sealed record TelegramChatMember(long UserId, bool IsBot, string Status, bool? IsMember = null)
{
    public bool IsPresent => Status is "creator" or "administrator" or "member"
        || Status == "restricted" && IsMember == true;
    public bool IsAdministrator => Status is "creator" or "administrator";
}

public sealed class TelegramTransportUnavailableException() : Exception("Telegram transport is unavailable.");
