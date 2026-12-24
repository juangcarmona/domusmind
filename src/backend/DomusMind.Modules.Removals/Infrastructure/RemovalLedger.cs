using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Removals.Infrastructure;

/// <summary>Writes and reads the ledger. Records are append-only: this type offers no update and no delete.</summary>
internal sealed class RemovalLedger(RemovalsDbContext db, TimeProvider clock) : IRemovalLedger
{
    /// <summary>Advisory lock key for ledger writers (the ASCII of "rmvl").</summary>
    private const long WriterLockKey = 0x726D766C;

    public async Task<RemovalRecord> RecordAsync(NewRemoval removal, CancellationToken cancellationToken)
    {
        Validate(removal);
        var entity = new RemovalRecordEntity
        {
            SourceKind = removal.SourceKind,
            SourceId = removal.SourceId,
            ReasonKind = removal.ReasonKind,
            RemovedAt = clock.GetUtcNow(),
            Retired = removal.Retired,
        };
        db.Records.Add(entity);

        // Writers take one transaction-scoped lock before the identity value is drawn, so records commit in sequence order. A reader that
        // has seen sequence N has therefore seen every record below N, and an incremental read never skips one (ADR-0027 decision 4).
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock({0})", [WriterLockKey], cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToRecord(entity);
    }

    public async Task<IReadOnlyList<RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken cancellationToken) =>
        await db.Records.AsNoTracking()
            .Where(r => r.Sequence > afterSequence)
            .OrderBy(r => r.Sequence)
            .Select(r => new RemovalRecord(r.Sequence, r.SourceKind, r.SourceId, r.ReasonKind, r.RemovedAt, r.Retired))
            .ToListAsync(cancellationToken);

    public Task<IReadOnlyList<RemovalRecord>> ReadAllAsync(CancellationToken cancellationToken) => ReadSinceAsync(0, cancellationToken);

    private static RemovalRecord ToRecord(RemovalRecordEntity e) => new(e.Sequence, e.SourceKind, e.SourceId, e.ReasonKind, e.RemovedAt, e.Retired);

    private static void Validate(NewRemoval removal)
    {
        Require(removal.SourceKind, RemovalRecordConfiguration.KindLength, nameof(removal.SourceKind));
        Require(removal.SourceId, RemovalRecordConfiguration.IdLength, nameof(removal.SourceId));
        Require(removal.ReasonKind, RemovalRecordConfiguration.ReasonLength, nameof(removal.ReasonKind));
        if (!RemovalReasons.All.Contains(removal.ReasonKind))
            throw new ArgumentException($"Unknown removal reason '{removal.ReasonKind}'.", nameof(removal));
    }

    private static void Require(string value, int maxLength, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new ArgumentException($"{name} must be 1 to {maxLength} characters.", name);
    }
}
