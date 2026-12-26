using System.Collections.Immutable;
using DomusMind.Modules.Documents.Contracts;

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
    private volatile bool _open;

    public DocumentRemovalState(bool open = false) => _open = open;

    /// <summary>Serializes reconciliation passes.</summary>
    internal SemaphoreSlim Lock { get; } = new(1, 1);

    internal bool FullPassDone { get; set; }

    internal long LastSequence { get; set; }

    public ImmutableHashSet<Guid> Removed => _removed;

    public bool IsOpen => _open;

    internal void Apply(IEnumerable<Guid> removed) => _removed = _removed.Union(removed);

    public void Open() => _open = true;

    public void Close() => _open = false;

    public void RequireOpen()
    {
        if (!_open) throw new DocumentException(503, "document_removal_ledger_unavailable");
    }
}
