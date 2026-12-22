using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramDocumentAnswerConsent(IOptionsMonitor<TelegramOptions> options)
    : ITelegramDocumentAnswerConsent
{
    public bool Allows(Guid householdId, Guid pairingId, long generation)
    {
        var current = options.CurrentValue;
        var enrollment = current.DocumentGroupAnswers;
        return current.DocumentGroupSearchEnabled && enrollment.Enabled && pairingId != Guid.Empty &&
            householdId != Guid.Empty && generation > 0 && enrollment.HouseholdId == householdId &&
            enrollment.PairingId == pairingId && enrollment.PairingGeneration == generation;
    }
}
