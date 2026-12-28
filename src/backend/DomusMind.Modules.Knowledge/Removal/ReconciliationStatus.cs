namespace DomusMind.Modules.Knowledge.Removal;

/// <summary>
/// Process-wide reconciliation state. One pass runs at a time; reads stay closed until a full pass has succeeded in this process,
/// so a restored schema is never trusted on the strength of its own bookkeeping.
/// </summary>
internal sealed class ReconciliationStatus
{
    public SemaphoreSlim Lock { get; } = new(1, 1);

    /// <summary>True once the whole ledger has been applied since this process started.</summary>
    public bool FullPassDone { get; set; }

    /// <summary>True while the last attempt to read the ledger failed; used to report an outage once, not on every read.</summary>
    public bool LedgerUnreadable { get; set; }
}
