using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>Lists and reads memory without a model. Every read purges the expired and compares each source with its owning module.</summary>
internal sealed class MemoryReader(KnowledgeDbContext db, SourceRecheck recheck, TimeProvider clock, IKnowledgeReadGate gate)
{
    public async Task<IReadOnlyList<MemoryView>> ListAsync(MemoryActor actor, string? type, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        await MemoryAccess.PurgeExpiredAsync(db, clock.GetUtcNow(), cancellationToken);
        var query = db.MemoryEntries.AsNoTracking().Where(MemoryAccess.ReadableBy(actor));
        if (type is not null) query = query.Where(e => e.Type == type);

        var entries = await query.OrderByDescending(e => e.CreatedAt).ThenBy(e => e.Id).ToListAsync(cancellationToken);
        entries = await ReadableSourcesAsync(actor, entries, cancellationToken);
        await recheck.ApplyAsync(entries, cancellationToken);
        entries = await ReadableSourcesAsync(actor, entries, cancellationToken);
        return await actor.IsCurrentAsync(cancellationToken) ? [.. entries.Select(MemoryAccess.ToView)] : [];
    }

    public async Task<Outcome<MemoryView>> ReadAsync(MemoryActor actor, Guid id, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        await MemoryAccess.PurgeExpiredAsync(db, clock.GetUtcNow(), cancellationToken);
        var entryId = new MemoryEntryId(id);
        var entry = await db.MemoryEntries.AsNoTracking().Where(MemoryAccess.ReadableBy(actor)).FirstOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        if (entry is null || !await CanReadSourceAsync(actor, entry, cancellationToken)) return Outcome<MemoryView>.Fail(Failure.NotFound, "memory.not_found");

        await recheck.ApplyAsync([entry], cancellationToken);
        return await CanReadSourceAsync(actor, entry, cancellationToken) && await actor.IsCurrentAsync(cancellationToken)
            ? Outcome<MemoryView>.Ok(MemoryAccess.ToView(entry))
            : Outcome<MemoryView>.Fail(Failure.NotFound, "memory.not_found");
    }

    private static async Task<List<MemoryEntry>> ReadableSourcesAsync(
        MemoryActor actor, IEnumerable<MemoryEntry> entries, CancellationToken cancellationToken)
    {
        var readable = new List<MemoryEntry>();
        var decisions = new Dictionary<(string? Module, string? Record, string? Version), bool>();
        foreach (var entry in entries)
        {
            var key = (entry.SourceModule, entry.SourceRecordId, entry.SourceVersion);
            if (!decisions.TryGetValue(key, out var allowed))
                decisions[key] = allowed = await CanReadSourceAsync(actor, entry, cancellationToken);
            if (allowed) readable.Add(entry);
        }
        return readable;
    }

    internal static Task<bool> CanReadSourceAsync(MemoryActor actor, MemoryEntry entry, CancellationToken cancellationToken) =>
        actor.CanReadSourceAsync(entry.SourceModule, entry.SourceRecordId, entry.SourceVersion, cancellationToken);
}
