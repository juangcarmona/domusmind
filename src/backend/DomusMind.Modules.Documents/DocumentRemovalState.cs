using System.Collections.Immutable;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Removals.Contracts;

namespace DomusMind.Modules.Documents;

/// <summary>The read gate of the Documents module (ADR-0027 decision 4): reads stay closed until the removal ledger has been applied.</summary>
public interface IDocumentReadGate
{
    /// <summary>Throws 503 while the module has not applied the latest ledger record, or cannot read the ledger.</summary>
    void RequireOpen();
}

/// <summary>
/// What the removal ledger says about documents, held in memory for one process. A removed document identity is never served again,
/// whatever an older restored database or volume says. A record names a document and grants nothing.
/// </summary>
public sealed class DocumentRemovalState : IDocumentReadGate
{
    /// <summary>The ledger source kind of a document: the name of the owning module (ADR-0027, ADR-0029 decision 8).</summary>
    internal const string SourceKind = "documents";

    private ImmutableHashSet<Guid> _removed = [];
    private ImmutableDictionary<(Guid Document, string Subject), (long Denied, long Lifted)> _standing =
        ImmutableDictionary<(Guid, string), (long, long)>.Empty;
    private volatile MemberDenials _denials = MemberDenials.None;
    private readonly object _standingLock = new();
    private volatile bool _open;

    public DocumentRemovalState(bool open = false) => _open = open;

    /// <summary>Serializes reconciliation passes.</summary>
    internal SemaphoreSlim Lock { get; } = new(1, 1);

    internal bool FullPassDone { get; set; }

    internal long LastSequence { get; set; }

    public ImmutableHashSet<Guid> Removed => _removed;

    public bool IsOpen => _open;

    /// <summary>The net denials the ledger holds: who is denied which document, and which documents lost Telegram group search.</summary>
    internal MemberDenials Denials => _denials;

    internal void Apply(IEnumerable<Guid> removed) => _removed = _removed.Union(removed);

    /// <summary>
    /// Replays member-scoped records. Each (document, subject) keeps the sequence of its latest restriction and of its latest lift,
    /// so the order the records arrive in does not matter and a record applied twice changes nothing. The subject is denied when
    /// the latest restriction is newer than the latest lift. A lift only ends a denial; it never opens a removed document.
    /// </summary>
    internal void ApplyMemberRecords(IEnumerable<RemovalRecord> records)
    {
        lock (_standingLock)
        {
            var standing = _standing;
            foreach (var record in records)
            {
                if (record.MemberId is not { } raw || !Guid.TryParse(record.SourceId, out var document)) continue;
                var subject = Guid.TryParse(raw, out var member) ? member.ToString("D") : raw;
                var key = (document, subject);
                var (denied, lifted) = standing.GetValueOrDefault(key);
                standing = record.ReasonKind switch
                {
                    RemovalReasons.Lifted => standing.SetItem(key, (denied, Math.Max(lifted, record.Sequence))),
                    RemovalReasons.Restricted or RemovalReasons.Revoked => standing.SetItem(key, (Math.Max(denied, record.Sequence), lifted)),
                    _ => standing,
                };
            }

            _standing = standing;
            _denials = MemberDenials.From(standing);
        }
    }

    public void Open() => _open = true;

    public void Close() => _open = false;

    public void RequireOpen()
    {
        if (!_open) throw new DocumentException(503, "document_removal_ledger_unavailable");
    }
}

/// <summary>An immutable view of the net member denials. It only ever narrows what the module's own audience grants.</summary>
internal sealed class MemberDenials
{
    internal static readonly MemberDenials None = new([], []);

    private readonly ImmutableDictionary<Guid, ImmutableHashSet<Guid>> _byDocument;
    private readonly ImmutableHashSet<Guid> _searchRevoked;

    private MemberDenials(ImmutableDictionary<Guid, ImmutableHashSet<Guid>> byDocument, ImmutableHashSet<Guid> searchRevoked)
    {
        _byDocument = byDocument;
        _searchRevoked = searchRevoked;
    }

    internal static MemberDenials From(ImmutableDictionary<(Guid Document, string Subject), (long Denied, long Lifted)> standing)
    {
        var byDocument = ImmutableDictionary.CreateBuilder<Guid, ImmutableHashSet<Guid>>();
        var search = ImmutableHashSet.CreateBuilder<Guid>();
        foreach (var ((document, subject), (denied, lifted)) in standing)
        {
            if (denied <= lifted) continue;
            if (subject == RemovalSubjects.TelegramSearch) search.Add(document);
            else if (Guid.TryParse(subject, out var member))
                byDocument[document] = byDocument.GetValueOrDefault(document, []).Add(member);
        }

        return new(byDocument.ToImmutable(), search.ToImmutable());
    }

    internal bool IsDenied(Guid document, Guid member) => _byDocument.TryGetValue(document, out var members) && members.Contains(member);

    internal bool IsSearchRevoked(Guid document) => _searchRevoked.Contains(document);

    internal IReadOnlyCollection<Guid> DeniedMembers(Guid document) =>
        _byDocument.TryGetValue(document, out var members) ? members : ImmutableHashSet<Guid>.Empty;

    /// <summary>The documents from which this member is denied.</summary>
    internal Guid[] DocumentsDeniedTo(Guid member) =>
        _byDocument.Where(pair => pair.Value.Contains(member)).Select(pair => pair.Key).ToArray();

    internal IEnumerable<KeyValuePair<Guid, ImmutableHashSet<Guid>>> All => _byDocument;

    internal IEnumerable<Guid> SearchRevoked => _searchRevoked;
}
