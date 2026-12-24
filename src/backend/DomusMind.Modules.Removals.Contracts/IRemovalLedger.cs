namespace DomusMind.Modules.Removals.Contracts;

/// <summary>Why a source stopped being readable. A record names the reason, never the content (ADR-0027 decision 5).</summary>
public static class RemovalReasons
{
    public const string Deleted = "deleted";
    public const string Restricted = "restricted";
    public const string Withdrawn = "withdrawn";
    public const string Expired = "expired";
    public const string Revoked = "revoked";

    public static readonly IReadOnlyList<string> All = [Deleted, Restricted, Withdrawn, Expired, Revoked];
}

/// <summary>A removal to record. <paramref name="Retired"/> means the source identity can never be published again.</summary>
public sealed record NewRemoval(string SourceKind, string SourceId, string ReasonKind, bool Retired);

/// <summary>A stored ledger record. The sequence orders records; it grants no access.</summary>
public sealed record RemovalRecord(long Sequence, string SourceKind, string SourceId, string ReasonKind, DateTimeOffset RemovedAt, bool Retired);

/// <summary>
/// The core-wide removal ledger (ADR-0027), kept in its own database. The command that removes something writes the
/// ledger first, then commits its own change. Modules that hold removable content reconcile against it.
/// </summary>
public interface IRemovalLedger
{
    Task<RemovalRecord> RecordAsync(NewRemoval removal, CancellationToken cancellationToken);

    /// <summary>Records with a sequence greater than <paramref name="afterSequence"/>, in sequence order.</summary>
    Task<IReadOnlyList<RemovalRecord>> ReadSinceAsync(long afterSequence, CancellationToken cancellationToken);

    Task<IReadOnlyList<RemovalRecord>> ReadAllAsync(CancellationToken cancellationToken);
}
