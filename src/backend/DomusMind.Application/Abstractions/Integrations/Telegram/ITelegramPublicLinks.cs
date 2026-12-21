namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface ITelegramPublicLinks
{
    string? InboxCaptureUrl { get; }
    string? DocumentUrl(Guid documentId) => null;
}
