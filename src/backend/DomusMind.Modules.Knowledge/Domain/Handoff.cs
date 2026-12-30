namespace DomusMind.Modules.Knowledge.Domain;

/// <summary>A finite handoff between two sessions: exact entry ids, an objective and a status. A receipt is an acknowledgement only.</summary>
internal sealed class Handoff
{
    public HandoffId Id { get; set; }
    public Guid? HouseholdId { get; set; }
    public int Version { get; set; }
    public string Sender { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string Objective { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset SealedAt { get; set; }
    public List<HandoffEntry> Entries { get; set; } = [];
}

internal sealed class HandoffEntry
{
    public HandoffId HandoffId { get; set; }
    public MemoryEntryId EntryId { get; set; }
    public int Ordinal { get; set; }
}

internal sealed class HandoffReceipt
{
    public Guid Id { get; set; }
    public HandoffId HandoffId { get; set; }
    public int HandoffVersion { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public DateTimeOffset AcknowledgedAt { get; set; }
}
