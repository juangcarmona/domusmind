namespace DomusMind.Contracts.Chats.Telegram;

public sealed record PairTelegramGroupRequest(string ChatId);
public sealed record AttestTelegramAudienceRequest(IReadOnlyList<Guid> BindingIds);
public sealed record ConfirmTelegramIdentityRequest(Guid ChallengeId);
public sealed record TelegramMutationResult(Guid Id, string State, string? Reason = null);
public sealed record TelegramChallengeIssued(Guid ChallengeId, string Instruction, DateTime ExpiresAtUtc);
public sealed record TelegramChallengeModel(Guid Id, DateTime ExpiresAtUtc, string? ObservedTelegramUserId);
public sealed record TelegramPairingModel(Guid Id, string BotId, string BotUsername, string ChatId,
    string ChatTitle, string State, string? Reason, long Generation);
public sealed record TelegramBindingModel(Guid Id, Guid PersonId, string TelegramUserId, bool IsOwn);
public sealed record TelegramIntegrationStatus(bool Enabled, bool CanManage, TelegramPairingModel? Pairing,
    IReadOnlyList<TelegramBindingModel> Bindings, TelegramChallengeModel? OwnChallenge)
{
    public TelegramShoppingActionSettings? ShoppingAction { get; init; }
    public TelegramShoppingActionSettings? FamilyActions { get; init; }
    public TelegramDocumentAnswerSettings? DocumentAnswers { get; init; }
}

public sealed record TelegramShoppingActionSettings(bool Available, bool Enabled, long Revision, int? DisclosureRevision = null);

public sealed record TelegramShoppingConsentRequest(Guid PairingId, long PairingGeneration, long ExpectedRevision,
    [property: System.Text.Json.Serialization.JsonRequired] bool Enabled, bool FamilyActions = false, int? DisclosureRevision = null);

public sealed record TelegramDocumentAnswerSettings(bool Available, bool Enabled, long Revision,
    int DisclosureRevision, bool FamilyPdfIntakeApproved);

public sealed record TelegramDocumentAnswerConsentRequest(Guid PairingId, long PairingGeneration, long ExpectedRevision,
    [property: System.Text.Json.Serialization.JsonRequired] bool Enabled, int? DisclosureRevision = null);
