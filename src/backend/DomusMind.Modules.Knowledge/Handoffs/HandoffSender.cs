using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Handoffs;

/// <summary>Seals a handoff that lists exact entries for a named recipient, and replaces it with a corrected version.</summary>
internal sealed class HandoffSender(KnowledgeDbContext db, TimeProvider clock, IKnowledgeReadGate gate)
{
    public const int MaxObjectiveLength = 2000;
    public const int MaxEntries = 100;

    public async Task<Outcome<HandoffSealed>> SealAsync(MemoryActor sender, SealHandoffRequest request, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        if (!MemoryActors.IsActor(sender.Name)) return Outcome<HandoffSealed>.Fail(Failure.Invalid, "handoff.sender_invalid");
        if (!MemoryActors.IsActor(request.Recipient)) return Outcome<HandoffSealed>.Fail(Failure.Invalid, "handoff.recipient_invalid");
        if (await ProblemAsync(sender, request.Objective, request.EntryIds, cancellationToken) is { } code)
            return Outcome<HandoffSealed>.Fail(Failure.Invalid, code);

        if (!await sender.IsCurrentAsync(cancellationToken)) return Outcome<HandoffSealed>.Fail(Failure.NotFound, "handoff.not_found");
        var handoff = new Handoff
        {
            Id = HandoffId.New(), Version = 1, HouseholdId = sender.HouseholdId, Sender = sender.Name, Recipient = request.Recipient, Objective = request.Objective.Trim(),
            Status = HandoffStates.Sealed, SealedAt = clock.GetUtcNow(),
            Entries = [.. request.EntryIds.Select((id, i) => new HandoffEntry { EntryId = new MemoryEntryId(id), Ordinal = i })],
        };
        db.Handoffs.Add(handoff);
        await db.SaveChangesAsync(cancellationToken);
        return Outcome<HandoffSealed>.Ok(new HandoffSealed(handoff.Id.Value, handoff.Version));
    }

    /// <summary>A correction is a new version of the same handoff. Acknowledgements of earlier versions no longer count.</summary>
    public async Task<Outcome<HandoffSealed>> CorrectAsync(MemoryActor sender, Guid id, CorrectHandoffRequest request, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var handoffId = new HandoffId(id);
        var handoff = await db.Handoffs.FirstOrDefaultAsync(h => h.Id == handoffId && h.HouseholdId == sender.HouseholdId && h.Sender == sender.Name, cancellationToken);
        if (handoff is null) return Outcome<HandoffSealed>.Fail(Failure.NotFound, "handoff.not_found");
        if (await ProblemAsync(sender, request.Objective, request.EntryIds, cancellationToken) is { } code)
            return Outcome<HandoffSealed>.Fail(Failure.Invalid, code);

        if (!await sender.IsCurrentAsync(cancellationToken)) return Outcome<HandoffSealed>.Fail(Failure.NotFound, "handoff.not_found");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.HandoffEntries.Where(e => e.HandoffId == handoffId).ExecuteDeleteAsync(cancellationToken);
        handoff.Version++;
        handoff.Objective = request.Objective.Trim();
        handoff.SealedAt = clock.GetUtcNow();
        db.HandoffEntries.AddRange(request.EntryIds.Select((entry, i) =>
            new HandoffEntry { HandoffId = handoffId, EntryId = new MemoryEntryId(entry), Ordinal = i }));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Outcome<HandoffSealed>.Ok(new HandoffSealed(id, handoff.Version));
    }

    /// <summary>Every listed entry must exist, be unexpired and be readable by the sender, and none may be a private note. One code covers the first three so nothing leaks.</summary>
    private async Task<string?> ProblemAsync(MemoryActor sender, string objective, IReadOnlyList<Guid> entryIds, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(objective)) return "handoff.objective_required";
        if (objective.Length > MaxObjectiveLength) return "handoff.objective_too_long";
        if (entryIds.Count > MaxEntries) return "handoff.too_many_entries";
        if (entryIds.Distinct().Count() != entryIds.Count) return "handoff.entries_duplicated";

        var now = clock.GetUtcNow();
        var ids = entryIds.Select(id => new MemoryEntryId(id)).ToList();
        var listable = await db.MemoryEntries.AsNoTracking().Where(MemoryAccess.ReadableBy(sender))
            .Where(e => ids.Contains(e.Id) && (e.ExpiresAt == null || e.ExpiresAt > now)).ToListAsync(cancellationToken);
        if (listable.Count != ids.Count) return "handoff.entry_not_listable";

        foreach (var entry in listable)
            if (!await MemoryReader.CanReadSourceAsync(sender, entry, cancellationToken))
                return "handoff.entry_not_listable";

        // A private note stays with its owner even in a handoff.
        return listable.Any(e => e.Type == MemoryTypes.PrivateNote) ? "handoff.private_note_not_shareable" : null;
    }
}
