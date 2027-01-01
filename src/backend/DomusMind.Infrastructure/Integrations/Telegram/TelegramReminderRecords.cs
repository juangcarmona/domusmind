namespace DomusMind.Infrastructure.Integrations.Telegram;

/// <summary>
/// One reminder that came due for a family group. The unique key is the Plan, the offset and the start of the Plan, so a reminder is
/// published once, and once more only when its Plan moves. For a routine the key is its ID, zero and the local date at midnight. It keeps no title and no name.
/// </summary>
public sealed class TelegramReminderRecord
{
    public Guid Id { get; set; }
    public Guid FamilyId { get; set; }
    public Guid PairingId { get; set; }
    public Guid PlanId { get; set; }
    public int MinutesBefore { get; set; }

    /// <summary>The local start of the Plan or the local date of the routine at midnight.</summary>
    public DateTime PlanStartsAt { get; set; }
    public DateTime QueuedAtUtc { get; set; }

    /// <summary>Pending, Sending, Confirmed, Failed, Uncertain or Skipped.</summary>
    public string State { get; set; } = "Pending";
    public string? Reason { get; set; }
    public int RetryCount { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public DateTime? ClaimedAtUtc { get; set; }
    public long? MessageId { get; set; }
}

/// <summary>
/// Until when the reminders of a household were looked at. A reminder set after its own time is behind this mark, so it is not sent;
/// after an outage the mark is old, so the reminders of that time are.
/// </summary>
public sealed class TelegramReminderScanRecord
{
    public Guid FamilyId { get; set; }
    public DateTime ScannedUntilUtc { get; set; }
}
