using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Handoffs;

/// <summary>
/// Opens a handoff for its recipient (complete or incomplete) and records an acknowledgement of one exact version. An acknowledgement
/// writes a receipt and nothing else: it neither accepts a proposal nor performs pending work (BR-MEMORY-IS-NOT-AUTHORITY).
/// </summary>
internal sealed class HandoffReceiver(KnowledgeDbContext db, SourceRecheck recheck, TimeProvider clock, IKnowledgeReadGate gate, MemoryReader memory)
{
    public async Task<Outcome<HandoffOpening>> OpenAsync(MemoryActor recipient, Guid id, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var handoff = await FindAsync(recipient, id, cancellationToken);
        if (handoff is null) return Outcome<HandoffOpening>.Fail(Failure.NotFound, "handoff.not_found");
        var opening = await OpenAsync(handoff, recipient, cancellationToken);
        return await recipient.IsCurrentAsync(cancellationToken)
            ? Outcome<HandoffOpening>.Ok(opening)
            : Outcome<HandoffOpening>.Fail(Failure.NotFound, "handoff.not_found");
    }

    public async Task<Outcome<bool>> AcknowledgeAsync(MemoryActor recipient, Guid id, int version, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var handoff = await FindAsync(recipient, id, cancellationToken);
        if (handoff is null) return Outcome<bool>.Fail(Failure.NotFound, "handoff.not_found");
        if (handoff.Version != version) return Outcome<bool>.Fail(Failure.Conflict, "handoff.version_not_current");
        if (!(await OpenAsync(handoff, recipient, cancellationToken)).Complete) return Outcome<bool>.Fail(Failure.Conflict, "handoff.incomplete");

        if (!await recipient.IsCurrentAsync(cancellationToken)) return Outcome<bool>.Fail(Failure.NotFound, "handoff.not_found");
        if (await HasReceiptAsync(handoff, cancellationToken)) return Outcome<bool>.Ok(true);
        db.HandoffReceipts.Add(new HandoffReceipt
        {
            Id = Guid.NewGuid(), HandoffId = handoff.Id, HandoffVersion = handoff.Version, Recipient = recipient.Name, AcknowledgedAt = clock.GetUtcNow(),
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A parallel acknowledgement of the same version may have won the unique index; anything else is a real failure.
            if (!await HasReceiptAsync(handoff, cancellationToken)) throw;
        }

        return Outcome<bool>.Ok(true);
    }

    private Task<Handoff?> FindAsync(MemoryActor recipient, Guid id, CancellationToken cancellationToken)
    {
        var handoffId = new HandoffId(id);
        return db.Handoffs.AsNoTracking().Include(h => h.Entries).FirstOrDefaultAsync(h => h.Id == handoffId && h.HouseholdId == recipient.HouseholdId && h.Recipient == recipient.Name, cancellationToken);
    }

    private Task<bool> HasReceiptAsync(Handoff handoff, CancellationToken cancellationToken) =>
        db.HandoffReceipts.AsNoTracking().AnyAsync(
            r => r.HandoffId == handoff.Id && r.HandoffVersion == handoff.Version && r.Recipient == handoff.Recipient, cancellationToken);

    /// <summary>
    /// Complete means every listed entry is delivered. An entry is delivered when it exists, has not expired, is not to be checked
    /// again, is not a private note and is readable by the recipient, or belongs to the sender who listed it. Otherwise nothing is shown, only the ids.
    /// </summary>
    private async Task<HandoffOpening> OpenAsync(Handoff handoff, MemoryActor recipient, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await MemoryAccess.PurgeExpiredAsync(db, now, cancellationToken);
        var listed = handoff.Entries.OrderBy(e => e.Ordinal).Select(e => e.EntryId).ToList();
        var found = await db.MemoryEntries.AsNoTracking().Where(e => e.HouseholdId == recipient.HouseholdId && !e.LegacyUnscoped && listed.Contains(e.Id)).ToListAsync(cancellationToken);
        await recheck.ApplyAsync(found, cancellationToken);

        var authorized = new List<MemoryEntry>();
        foreach (var entry in found)
            if (await MemoryReader.CanReadSourceAsync(recipient, entry, cancellationToken))
                authorized.Add(entry);

        var acknowledged = await HasReceiptAsync(handoff, cancellationToken);
        var candidates = authorized
            .Where(e => !MemoryAccess.IsExpired(e, now) && e.State != MemoryEntryStates.CheckAgain && e.Type != MemoryTypes.PrivateNote
                        && (e.Owner == handoff.Sender || MemoryAccess.MayRead(e, recipient)))
            .ToList();
        var delivered = (await memory.RevalidateAsync(recipient, candidates, cancellationToken)).ToDictionary(e => e.Id);
        var missing = listed.Where(id => !delivered.ContainsKey(id)).Select(id => id.Value).ToList();
        var entries = missing.Count == 0 ? listed.Select(id => MemoryAccess.ToView(delivered[id])).ToList() : [];
        return new HandoffOpening(handoff.Id.Value, handoff.Version, handoff.Sender, handoff.Objective, missing.Count == 0, acknowledged, entries, missing);
    }
}
