namespace DomusMind.Modules.Knowledge.Domain;

/// <summary>Remembered content with an owner, an audience, a lifetime and, when derived, its source. Memory is never authority.</summary>
internal sealed class MemoryEntry
{
    public MemoryEntryId Id { get; set; }
    public Guid? HouseholdId { get; set; }
    public bool LegacyUnscoped { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string? SourceModule { get; set; }
    public string? SourceRecordId { get; set; }
    public string? SourceVersion { get; set; }
    public string State { get; set; } = string.Empty;
    public int Version { get; set; }
    public int? AcceptedVersion { get; set; }
    public string? AcceptedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public string Body { get; set; } = string.Empty;
}
