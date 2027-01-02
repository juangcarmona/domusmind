namespace DomusMind.Application.Features.Chats.Telegram;

// Integration control records. They are not domain aggregates or conversation history.
public sealed class TelegramPairingRecord
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public long BotId { get; set; }
    public string BotUsername { get; set; } = "";
    public long ChatId { get; set; }
    public string ChatTitle { get; set; } = "";
    public string State { get; set; } = "Draft";
    public string? Reason { get; set; }
    public Guid ManagerUserId { get; set; }
    public long Generation { get; set; } = 1;
    public long Revision { get; set; } = 1;
    public Guid? ShoppingAuthorizerUserId { get; set; }
    public long? ShoppingConsentGeneration { get; set; }
    public long ShoppingConsentRevision { get; set; }
    public Guid? FamilyActionAuthorizerUserId { get; set; }
    public long? FamilyActionConsentGeneration { get; set; }
    public long FamilyActionConsentRevision { get; set; }
    public int FamilyActionDisclosureRevision { get; set; }
    public Guid? DocumentAnswerAuthorizerUserId { get; set; }
    public long? DocumentAnswerConsentGeneration { get; set; }
    public long DocumentAnswerConsentRevision { get; set; }
    public int DocumentAnswerDisclosureRevision { get; set; }
    public long EvidenceEpoch { get; set; }
    public string AttestedBindingIdsJson { get; set; } = "[]";
    public DateTime? AttestedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

// Deletion authority survives integration cleanup without retaining Telegram identities or access grants.
public sealed class TelegramDisconnectedConversation
{
    public Guid PairingId { get; set; }
    public Guid FamilyId { get; set; }
    public long Revision { get; set; }
    public DateTime DisconnectedAtUtc { get; set; }
    public Guid[] MemberIds { get; set; } = [];
    public bool CompleteRoster { get; set; }
}

public sealed class TelegramIdentityBindingRecord
{
    // Null means a legacy binding with an unknown start. A known interruption must never regain that fallback.
    public const long PendingEntry = long.MaxValue;
    public Guid Id { get; set; }
    public Guid PairingId { get; set; }
    public Guid FamilyId { get; set; }
    public Guid UserId { get; set; }
    public Guid PersonId { get; set; }
    public long BotId { get; set; }
    public long TelegramUserId { get; set; }
    public long Revision { get; set; } = 1;
    public long? HistoryStartGeneration { get; set; }
    public bool AllowEarlierOwnTurns { get; set; }
    public DateTime ProvedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

public sealed class TelegramBindingChallengeRecord
{
    public Guid Id { get; set; }
    public Guid PairingId { get; set; }
    public Guid FamilyId { get; set; }
    public Guid UserId { get; set; }
    public string NonceHash { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public long? ObservedTelegramUserId { get; set; }
    public long? ObservedUpdateId { get; set; }
    public DateTime? ObservedAtUtc { get; set; }
    public bool IsClosed { get; set; }
    public long Revision { get; set; } = 1;
}

public sealed class TelegramSecurityAuditRecord
{
    public Guid Id { get; set; }
    public Guid PairingId { get; set; }
    public Guid? BindingId { get; set; }
    public Guid? GrantId { get; set; }
    public Guid? JobId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = "";
    public DateTime AtUtc { get; set; }
}
