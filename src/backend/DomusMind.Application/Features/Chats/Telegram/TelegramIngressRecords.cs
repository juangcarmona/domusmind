namespace DomusMind.Application.Features.Chats.Telegram;

// Persistent controls survive execution-metadata expiry. No raw update or ordinary text is stored.
public sealed class TelegramStreamRecord
{
    public long BotId { get; set; }
    public Guid OwnerId { get; set; }
    public long Epoch { get; set; }
    public long NextOffset { get; set; }
    public DateTime TimeFloorUtc { get; set; }
    public DateTime LeaseExpiresAtUtc { get; set; }
    public DateTime? LastPollAtUtc { get; set; }
    public bool IsContinuous { get; set; }
    public string? Fault { get; set; }
}

// Grant creation/revocation and disclosures are exposed by the authorized-answer slice (#397).
public sealed class TelegramReadGrantRecord
{
    public Guid Id { get; set; }
    public Guid PairingId { get; set; }
    public Guid FamilyId { get; set; }
    public Guid AuthorizerUserId { get; set; }
    public long PairingGeneration { get; set; }
    public long Revision { get; set; } = 1;
    public string CapabilitiesJson { get; set; } = "[]";
    public string ResourceIdsJson { get; set; } = "[]";
    public string ReadTimeZone { get; set; } = "";
    public bool AllowInference { get; set; }
    public string? DisclosedHerdRevision { get; set; }
    public string DisclosedRouteRevision { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

public sealed class TelegramExecutionRecord
{
    public Guid Id { get; set; }
    public Guid PairingId { get; set; }
    public Guid FamilyId { get; set; }
    public long BotId { get; set; }
    public long UpdateId { get; set; }
    public long ChatId { get; set; }
    public long ReplyToMessageId { get; set; }
    public Guid ProcessOwnerId { get; set; }
    public DateTime SourceSentAtUtc { get; set; }
    public Guid? BindingId { get; set; }
    public bool IsShoppingAction { get; set; }
    public bool IsFamilyAction { get; set; }
    public bool IsFamilyPolicyRequest { get; set; }
    public bool IsFamilyTimePrompt { get; set; }
    public Guid? FamilyTimePromptId { get; set; }
    public bool IsDocumentSearch { get; set; }
    public Guid? JobId { get; set; }
    public long? JobRevision { get; set; }
    public DateOnly? ScheduledLocalDate { get; set; }
    public TimeOnly? ScheduledLocalTime { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public int RetryCount { get; set; }
    public Guid GrantId { get; set; }
    public long PairingGeneration { get; set; }
    public long BindingRevision { get; set; }
    public long GrantRevision { get; set; }
    public long StreamEpoch { get; set; }
    public string State { get; set; } = "Accepted";
    public string? Reason { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime BodyExpiresAtUtc { get; set; }
    public byte[]? InputCiphertext { get; set; }
    public byte[]? ResultCiphertext { get; set; }
    public string? SpecialistSource { get; set; }
    public Guid? SpecialistExecutionId { get; set; }
    public string? SpecialistModel { get; set; }
    public Guid? ClaimId { get; set; }
    public DateTime? ClaimExpiresAtUtc { get; set; }
    public long Revision { get; set; } = 1;
}
