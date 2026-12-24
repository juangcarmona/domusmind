using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Infrastructure;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>Lists and reads memory without a model. Every read purges the expired and compares each source with its owning module.</summary>
internal sealed class MemoryReader
{
    public MemoryReader(KnowledgeDbContext db, SourceRecheck recheck, TimeProvider clock)
    {
    }

    public Task<IReadOnlyList<MemoryView>> ListAsync(string actor, string? type, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<Outcome<MemoryView>> ReadAsync(string actor, Guid id, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
