namespace DomusMind.Modules.Removals.Infrastructure;

/// <summary>One ledger row: what was removed and why, never its content (ADR-0027 decision 5).</summary>
internal sealed class RemovalRecordEntity
{
    public long Sequence { get; set; }
    public string SourceKind { get; set; } = string.Empty;
    public string SourceId { get; set; } = string.Empty;
    public string ReasonKind { get; set; } = string.Empty;
    public DateTimeOffset RemovedAt { get; set; }
    public bool Retired { get; set; }
    public string? MemberId { get; set; }
}
