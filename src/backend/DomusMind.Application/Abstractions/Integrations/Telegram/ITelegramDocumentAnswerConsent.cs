namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface ITelegramDocumentAnswerConsent
{
    bool Allows(Guid householdId, Guid pairingId, long generation);
}
