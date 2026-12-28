namespace DomusMind.Modules.Knowledge.Removal;

/// <summary>
/// How a withdrawn memory entry is named in the core removal ledger: the source kind is <see cref="SourceKind"/> and the source id is the
/// entry id. It is not an owning module, so the reconciler purges the entry instead of blocking a source.
/// </summary>
internal static class MemoryRemoval
{
    public const string SourceKind = "knowledge-memory";
}
