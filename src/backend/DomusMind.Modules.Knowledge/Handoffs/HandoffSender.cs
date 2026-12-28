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

    public async Task<Outcome<HandoffSealed>> SealAsync(string sender, SealHandoffRequest request, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        if (!MemoryActors.IsActor(sender)) return Outcome<HandoffSealed>.Fail(Failure.Invalid, "handoff.sender_invalid");
        if (!MemoryActors.IsActor(request.Recipient)) return Outcome<HandoffSealed>.Fail(Failure.Invalid, "handoff.recipient_invalid");
        if (await ProblemAsync(sender, request.Objective, request.EntryIds, cancellationToken) is { } code)
            return Outcome<HandoffSealed>.Fail(Failure.Invalid, code);

        var handoff = new Handoff
        {
            Id = HandoffId.New(), Version = 1, Sender = sender, Recipient = request.Recipient, Objective = request.Objective.Trim(),
            Status = HandoffStates.Sealed, SealedAt = clock.GetUtcNow(),
            Entries = [.. request.EntryIds.Select((id, i) => new HandoffEntry { EntryId = new MemoryEntryId(id), Ordinal = i })],
        };
        db.Handoffs.Add(handoff);
        await db.SaveChangesAsync(cancellationToken);
        return Outcome<HandoffSealed>.Ok(new HandoffSealed(handoff.Id.Value, handoff.Version));
    }

    /// <summary>A correction is a new version of the same handoff. Acknowledgements of earlier versions no longer count.</summary>
    public async Task<Outcome<HandoffSealed>> CorrectAsync(string sender, Guid id, CorrectHandoffRequest request, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var handoffId = new HandoffId(id);
        var handoff = await db.Handoffs.FirstOrDefaultAsync(h => h.Id == handoffId && h.Sender == sender, cancellationToken);
        if (handoff is null) return Outcome<HandoffSealed>.Fail(Failure.NotFound, "handoff.not_found");
        if (await ProblemAsync(sender, request.Objective, request.EntryIds, cancellationToken) is { } code)
            return Outcome<HandoffSealed>.Fail(Failure.Invalid, code);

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
    private async Task<string?> ProblemAsync(string sender, string objective, IReadOnlyList<Guid> entryIds, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(objective)) return "handoff.objective_required";
        if (objective.Length > MaxObjectiveLength) return "handoff.objective_too_long";
        if (entryIds.Count > MaxEntries) return "handoff.too_many_entries";
        if (entryIds.Distinct().Count() != entryIds.Count) return "handoff.entries_duplicated";

        var now = clock.GetUtcNow();
        var ids = entryIds.Select(id => new MemoryEntryId(id)).ToList();
        var listable = await db.MemoryEntries.AsNoTracking().Where(MemoryAccess.ReadableBy(sender))
            .Where(e => ids.Contains(e.Id) && (e.ExpiresAt == null || e.ExpiresAt > now)).CountAsync(cancellationToken);
        if (listable != ids.Count) return "handoff.entry_not_listable";

        // A private note stays with its owner: a handoff never carries one (FR-AGENT-MEMORY, UC-CONTINUE-AGENT-WORK). To pass the
        // thought on, the sender records it again as session context.
        var includesPrivateNote = await db.MemoryEntries.AsNoTracking().AnyAsync(e => ids.Contains(e.Id) && e.Type == MemoryTypes.PrivateNote, cancellationToken);
        return includesPrivateNote ? "handoff.private_note_not_shareable" : null;
    }
}
