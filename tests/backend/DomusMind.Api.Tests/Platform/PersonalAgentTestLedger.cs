using DomusMind.Modules.Removals.Contracts;

namespace DomusMind.Api.Tests.Platform;

internal sealed class PersonalAgentTestLedger : IRemovalLedger
{
    private readonly List<RemovalRecord> records = [];
    public bool Available { get; set; } = true;

    public Task<RemovalRecord> RecordAsync(NewRemoval removal, CancellationToken ct)
    {
        if (!Available) return Task.FromException<RemovalRecord>(new IOException("unavailable test ledger"));
        lock (records)
        {
            var record = new RemovalRecord(records.Count + 1, removal.SourceKind, removal.SourceId,
                removal.ReasonKind, DateTimeOffset.UtcNow, removal.Retired, removal.MemberId);
            records.Add(record);
            return Task.FromResult(record);
        }
    }

    public Task<IReadOnlyList<RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken ct)
    {
        if (!Available) return Task.FromException<IReadOnlyList<RemovalRecord>>(new IOException("unavailable test ledger"));
        lock (records)
            return Task.FromResult<IReadOnlyList<RemovalRecord>>(records.Where(record => record.Sequence > afterSequence).ToArray());
    }

    public Task<IReadOnlyList<RemovalRecord>> ReadAllAsync(CancellationToken ct) => ReadSinceAsync(0, ct);
}
