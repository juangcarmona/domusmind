using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>Lists and reads memory without a model. Every read purges the expired and compares each source with its owning module.</summary>
internal sealed class MemoryReader(KnowledgeDbContext db, SourceRecheck recheck, TimeProvider clock, IKnowledgeReadGate gate)
{
    public async Task<IReadOnlyList<MemoryView>> ListAsync(string actor, string? type, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        await MemoryAccess.PurgeExpiredAsync(db, clock.GetUtcNow(), cancellationToken);
        var query = db.MemoryEntries.AsNoTracking().Where(MemoryAccess.ReadableBy(actor));
        if (type is not null) query = query.Where(e => e.Type == type);

        var entries = await query.OrderByDescending(e => e.CreatedAt).ThenBy(e => e.Id).ToListAsync(cancellationToken);
        await recheck.ApplyAsync(entries, cancellationToken);
        return [.. entries.Select(MemoryAccess.ToView)];
    }

    public async Task<Outcome<MemoryView>> ReadAsync(string actor, Guid id, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        await MemoryAccess.PurgeExpiredAsync(db, clock.GetUtcNow(), cancellationToken);
        var entryId = new MemoryEntryId(id);
        var entry = await db.MemoryEntries.AsNoTracking().Where(MemoryAccess.ReadableBy(actor)).FirstOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null) return Outcome<MemoryView>.Fail(Failure.NotFound, "memory.not_found");

        await recheck.ApplyAsync([entry], cancellationToken);
        return Outcome<MemoryView>.Ok(MemoryAccess.ToView(entry));
    }
}
