using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramSpecialistProvenance(string Source, string ExecutionId, string Model);

public sealed record TelegramProducedAnswer(IReadOnlyList<string> Parts, string Producer,
    Guid? TargetId = null, string? Model = null, bool FallbackOccurred = false, IReadOnlyList<GroupDocumentEvidence>? DocumentEvidence = null,
    TelegramSpecialistProvenance? Specialist = null,
    IReadOnlyList<TelegramShoppingEvidence>? ShoppingEvidence = null, DateTime? OfferExpiresAtUtc = null,
    bool IsFamilyTimePrompt = false, TelegramAgendaActionEvidence? AgendaActionEvidence = null, IReadOnlyList<TelegramInlineButton>? Buttons = null, TelegramOwlCompletion? Owl = null,
    IReadOnlyList<HomeReadRevision>? HomeDisclosure = null, IReadOnlyList<RememberedFactVersion>? FactEvidence = null,
    IReadOnlyList<TelegramToolEvidence>? ToolEvidence = null, long? FamilyActionRevision = null, bool IsFamilyPolicyOffer = false, Guid? ConversationGrantId = null);
