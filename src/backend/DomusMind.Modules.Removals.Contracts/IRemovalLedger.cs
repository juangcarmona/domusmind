namespace DomusMind.Modules.Removals.Contracts;

/// <summary>Why a source stopped being readable. A record names the reason, never the content (ADR-0027 decision 5).</summary>
public static class RemovalReasons
{
    public const string Deleted = "deleted";
    public const string Restricted = "restricted";
    public const string Withdrawn = "withdrawn";
    public const string Expired = "expired";
    public const string Revoked = "revoked";

    /// <summary>Ends the denial of one member on one source. It never reopens a source that was deleted and grants nothing.</summary>
    public const string Lifted = "lifted";

    public static readonly IReadOnlyList<string> All = [Deleted, Restricted, Withdrawn, Expired, Revoked, Lifted];

    /// <summary>The reasons a record may carry when it names a member: the member-scoped kinds of ADR-0027 (amendment 1).</summary>
    public static readonly IReadOnlyList<string> MemberScoped = [Restricted, Revoked, Lifted];
}

/// <summary>
/// The reserved subject of a member-scoped record that is not a member: the Telegram group-search audience of a document.
/// A <c>revoked</c> record for it ends group search of that document, whoever is in the group.
/// </summary>
public static class RemovalSubjects
{
    public const string TelegramSearch = "telegram-search";
}

/// <summary>
/// A removal to record. <paramref name="Retired"/> means the source identity can never be published again. A record that carries a
/// <paramref name="MemberId"/> is member-scoped (<c>restricted</c>, <c>revoked</c> or <c>lifted</c>): it closes nothing for anybody else,
/// names the member (or <see cref="RemovalSubjects.TelegramSearch"/>) and never names content.
/// </summary>
public sealed record NewRemoval(string SourceKind, string SourceId, string ReasonKind, bool Retired, string? MemberId = null);

/// <summary>A stored ledger record. The sequence orders records; it grants no access.</summary>
public sealed record RemovalRecord(long Sequence, string SourceKind, string SourceId, string ReasonKind, DateTimeOffset RemovedAt, bool Retired, string? MemberId = null);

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

    /// <summary>Every record for the given kind of source, in sequence order.</summary>
    async Task<IReadOnlyList<RemovalRecord>> ReadKindAsync(string sourceKind, CancellationToken cancellationToken) =>
        (await ReadAllAsync(cancellationToken)).Where(record => record.SourceKind == sourceKind).ToArray();

    /// <summary>Every record that names one source, in sequence order.</summary>
    async Task<IReadOnlyList<RemovalRecord>> ReadSourceAsync(string sourceKind, string sourceId, CancellationToken cancellationToken) =>
        (await ReadAllAsync(cancellationToken)).Where(r => r.SourceKind == sourceKind && r.SourceId == sourceId).ToArray();
}
