namespace DomusMind.Modules.Knowledge.Removal;

/// <summary>
/// Open only when every removal the core ledger names has been applied (ADR-0027 decision 4). Search, memory and handoffs ask it
/// before they read, and the indexer before it writes. Asking applies the records that arrived since the last answer, so a removal
/// takes effect before the next read is served.
/// </summary>
internal interface IKnowledgeReadGate
{
    /// <summary>False while the ledger cannot be read or its latest record has not been applied.</summary>
    Task<bool> IsOpenAsync(CancellationToken cancellationToken);
}

/// <summary>Raised by a service that was asked to read or write while the gate is closed. Endpoints turn it into 503.</summary>
internal sealed class KnowledgeClosedException()
    : Exception("Knowledge reads are closed until the removal ledger has been read and applied.");
