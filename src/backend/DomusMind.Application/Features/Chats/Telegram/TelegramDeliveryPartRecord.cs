namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramDeliveryPartRecord
{
    public Guid ExecutionId { get; set; }
    public int Index { get; set; }
    public string State { get; set; } = "Pending";
    public Guid? ClaimId { get; set; }
    public DateTime? AttemptedAtUtc { get; set; }
    public long? MessageId { get; set; }
    public string? Reason { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public byte[]? KeyboardCiphertext { get; set; }
    public DateTime? KeyboardExpiresAtUtc { get; set; }
    public DateTime? KeyboardRetirementAttemptedAtUtc { get; set; }
    public long Revision { get; set; } = 1;
}
