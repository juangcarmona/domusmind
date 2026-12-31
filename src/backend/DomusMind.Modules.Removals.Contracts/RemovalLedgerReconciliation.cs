namespace DomusMind.Modules.Removals.Contracts;

/// <summary>Reads a ledger snapshot for reconciliation while validating the module's last applied sequence (ADR-0027).</summary>
public static class RemovalLedgerReconciliation
{
    public static async Task<IReadOnlyList<RemovalRecord>> ReadForReconciliationAsync(
        this IRemovalLedger ledger, bool full, long lastApplied, CancellationToken cancellationToken)
    {
        var records = full
            ? await ledger.ReadAllAsync(cancellationToken)
            : await ledger.ReadSinceAsync(Math.Max(0, lastApplied - 1), cancellationToken);

        // Fetch the checkpoint in the same read as the new records. An empty delta alone cannot distinguish
        // an up-to-date module from one whose ledger was rolled back.
        if (lastApplied == 0) return records;
        if (!records.Any(record => record.Sequence == lastApplied))
            throw new InvalidOperationException($"The removal ledger is missing applied sequence {lastApplied}.");

        return full ? records : records.Where(record => record.Sequence > lastApplied).ToArray();
    }
}
