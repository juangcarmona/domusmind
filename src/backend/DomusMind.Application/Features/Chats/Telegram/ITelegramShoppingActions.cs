namespace DomusMind.Application.Features.Chats.Telegram;

public interface ITelegramShoppingActions
{
    Task<TelegramProducedAnswer?> OfferAgentAsync(TelegramExecutionRecord execution, TelegramFamilyIntent intent, Guid conversationGrantId,
        CancellationToken ct) => Task.FromResult<TelegramProducedAnswer?>(null);
    Task<bool> IsOwlShoppingResultAsync(Guid origin, CancellationToken ct);
    Task<bool> IsRecentShoppingResultAsync(Guid origin, CancellationToken ct);
    Task<bool> IsLiveFamilyPromptAsync(Guid origin, CancellationToken ct);
    Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord execution, string original, CancellationToken ct);
    Task<bool> IsEvidenceCurrentAsync(TelegramExecutionRecord execution, IReadOnlyList<TelegramShoppingEvidence>? evidence, CancellationToken ct);
    Task<bool> IsAgendaEvidenceCurrentAsync(TelegramExecutionRecord execution, TelegramAgendaActionEvidence? evidence, CancellationToken ct);
}
public sealed record TelegramShoppingEvidence(Guid ListId, string? DisplayName, DateTime? OfferExpiresAtUtc = null,
    bool RequiresListsRead = false, IReadOnlyList<Guid>? ItemIds = null, bool Purchased = false);
public sealed record TelegramAgendaActionEvidence(Guid PlanId, DateOnly Date, TimeOnly Time, string Title);
