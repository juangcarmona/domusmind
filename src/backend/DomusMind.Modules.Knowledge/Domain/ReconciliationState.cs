namespace DomusMind.Modules.Knowledge.Domain;

/// <summary>The single row that records how much of the removal ledger this module has applied (ADR-0027 decision 4).</summary>
internal sealed class ReconciliationState
{
    public const int SingleRowId = 1;
    public const string Pending = "pending";
    public const string Applied = "applied";

    public int Id { get; set; } = SingleRowId;
    public Guid IndexGeneration { get; set; }
    public long LastAppliedSequence { get; set; }
    public DateTimeOffset? AppliedAt { get; set; }
    public string Status { get; set; } = Pending;
    public string? DatabaseIdentity { get; set; }
}
