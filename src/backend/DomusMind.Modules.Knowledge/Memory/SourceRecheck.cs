using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>
/// Compares the source of each entry with the owning module's current version through its contract. An entry whose source changed
/// or was removed is marked to be checked again and stored that way. An owning module that cannot answer leaves the entry unusable
/// for this read without changing it.
/// </summary>
internal sealed class SourceRecheck
{
    public SourceRecheck(KnowledgeDbContext db, IEnumerable<DomusMind.Modules.Knowledge.Contracts.ISourceVersions> versions)
    {
    }

    /// <summary>Updates <see cref="MemoryEntry.State"/> of the given detached entries in place and stores the marks.</summary>
    public Task ApplyAsync(IReadOnlyList<MemoryEntry> entries, CancellationToken cancellationToken) => throw new NotImplementedException();
}
