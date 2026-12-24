using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>Writes memory: record, edit, accept an exact version, withdraw and purge what expired. Memory authorizes nothing.</summary>
internal sealed class MemoryEntries(KnowledgeDbContext db, TimeProvider clock, IMemoryAcceptanceAuthority authority, SourceRecheck recheck, IKnowledgeReadGate gate, IRemovalLedger ledger)
{
    public const int MaxBodyLength = 8000;

    public async Task<Outcome<MemoryView>> RecordAsync(string owner, RecordMemoryRequest request, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var now = clock.GetUtcNow();
        if (Check(owner, request, now) is { } code) return Outcome<MemoryView>.Fail(Failure.Invalid, code);
        if (request.Source is { } source && await SourceIsRemovedAsync(source, cancellationToken))
            return Outcome<MemoryView>.Fail(Failure.Conflict, "memory.source_removed");

        var entry = new MemoryEntry
        {
            Id = MemoryEntryId.New(), Type = request.Type, Owner = owner, Audience = request.Audience,
            SourceModule = request.Source?.Module, SourceRecordId = request.Source?.RecordId, SourceVersion = request.Source?.Version,
            State = MemoryTypes.NeedsAcceptance(request.Type) ? MemoryEntryStates.Proposal : MemoryEntryStates.Accepted,
            Version = 1, CreatedAt = now, ExpiresAt = request.ExpiresAt, Body = request.Body.Trim(),
        };
        db.MemoryEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        return Outcome<MemoryView>.Ok(MemoryAccess.ToView(entry));
    }

    public async Task<Outcome<MemoryView>> EditAsync(string owner, Guid id, string body, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var now = clock.GetUtcNow();
        var entry = await FindAsync(id, now, cancellationToken);
        if (entry is null || entry.Owner != owner) return Outcome<MemoryView>.Fail(Failure.NotFound, "memory.not_found");
        if (!MemoryTypes.NeedsAcceptance(entry.Type)) return Outcome<MemoryView>.Fail(Failure.Invalid, "memory.type_not_editable");
        if (BodyProblem(body) is { } code) return Outcome<MemoryView>.Fail(Failure.Invalid, code);

        // An edit is a new proposal: the exact version that was accepted is gone (BR-MEMORY-IS-NOT-AUTHORITY).
        entry.Body = body.Trim();
        entry.Version++;
        if (entry.State != MemoryEntryStates.CheckAgain) entry.State = MemoryEntryStates.Proposal;
        entry.AcceptedVersion = null;
        entry.AcceptedBy = null;
        await db.SaveChangesAsync(cancellationToken);
        return Outcome<MemoryView>.Ok(MemoryAccess.ToView(entry));
    }

    public async Task<Outcome<MemoryView>> AcceptAsync(Guid member, Guid id, int version, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var actor = MemoryActors.Member(member);
        var entry = await FindAsync(id, clock.GetUtcNow(), cancellationToken);
        if (entry is null || !MemoryAccess.MayRead(entry, actor)) return Outcome<MemoryView>.Fail(Failure.NotFound, "memory.not_found");
        if (!await authority.MayAcceptAsync(member, cancellationToken)) return Outcome<MemoryView>.Fail(Failure.Forbidden, "memory.acceptance_not_permitted");
        if (!MemoryTypes.NeedsAcceptance(entry.Type)) return Outcome<MemoryView>.Fail(Failure.Invalid, "memory.type_not_acceptable");

        await recheck.ApplyAsync([entry], cancellationToken);
        if (entry.State == MemoryEntryStates.CheckAgain) return Outcome<MemoryView>.Fail(Failure.Conflict, "memory.check_again");
        if (entry.State != MemoryEntryStates.Proposal) return Outcome<MemoryView>.Fail(Failure.Conflict, "memory.not_a_proposal");
        if (entry.Version != version) return Outcome<MemoryView>.Fail(Failure.Conflict, "memory.version_not_current");

        entry.State = MemoryEntryStates.Accepted;
        entry.AcceptedVersion = entry.Version;
        entry.AcceptedBy = actor;
        await db.SaveChangesAsync(cancellationToken);
        return Outcome<MemoryView>.Ok(MemoryAccess.ToView(entry));
    }

    /// <summary>The owner may withdraw its entry; a household member may withdraw any entry they can read.</summary>
    public async Task<Outcome<bool>> WithdrawAsync(string actor, Guid id, CancellationToken cancellationToken)
    {
        if (!await gate.IsOpenAsync(cancellationToken)) throw new KnowledgeClosedException();
        var entry = await FindAsync(id, clock.GetUtcNow(), cancellationToken);
        if (entry is null || !MemoryAccess.MayRead(entry, actor)) return Outcome<bool>.Fail(Failure.NotFound, "memory.not_found");
        if (entry.Owner != actor && !MemoryActors.IsMember(actor)) return Outcome<bool>.Fail(Failure.Forbidden, "memory.withdrawal_not_permitted");

        // The ledger is written first (ADR-0027 decision 3): if the entry row comes back with an older backup, the next reconciliation
        // removes it again. The identity is retired because an entry id is never reused. The record names the entry and carries no text.
        await ledger.RecordAsync(new NewRemoval(MemoryRemoval.SourceKind, id.ToString(), RemovalReasons.Withdrawn, Retired: true), cancellationToken);
        db.MemoryEntries.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
        return Outcome<bool>.Ok(true);
    }

    /// <summary>Memory derived from a withdrawn, expired or retired source is blocked with it (ADR-0027 decision 6).</summary>
    private Task<bool> SourceIsRemovedAsync(MemorySourceRef source, CancellationToken cancellationToken) =>
        db.Sources.AsNoTracking().AnyAsync(
            s => s.OwningModule == source.Module && s.SourceId == source.RecordId && s.State != KnowledgeSourceStates.Published, cancellationToken);

    public Task<int> PurgeExpiredAsync(CancellationToken cancellationToken) =>
        MemoryAccess.PurgeExpiredAsync(db, clock.GetUtcNow(), cancellationToken);

    private async Task<MemoryEntry?> FindAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var entryId = new MemoryEntryId(id);
        var entry = await db.MemoryEntries.FirstOrDefaultAsync(e => e.Id == entryId, cancellationToken);
        return entry is null || MemoryAccess.IsExpired(entry, now) ? null : entry;
    }

    private static string? Check(string owner, RecordMemoryRequest request, DateTimeOffset now)
    {
        if (!MemoryActors.IsActor(owner)) return "memory.owner_invalid";
        if (!MemoryTypes.All.Contains(request.Type)) return "memory.type_unknown";
        if (request.Audience != MemoryActors.Household && !MemoryActors.IsActor(request.Audience)) return "memory.audience_invalid";
        if (request.Type == MemoryTypes.PrivateNote && request.Audience != owner) return "memory.private_note_audience";
        if (BodyProblem(request.Body) is { } body) return body;
        if (request.ExpiresAt <= now) return "memory.end_date_in_the_past";
        return SourceProblem(request.Source);
    }

    private static string? BodyProblem(string? body) =>
        string.IsNullOrWhiteSpace(body) ? "memory.body_required" : body.Length > MaxBodyLength ? "memory.body_too_long" : null;

    private static string? SourceProblem(MemorySourceRef? source) => source switch
    {
        null => null,
        _ when string.IsNullOrWhiteSpace(source.Module) || string.IsNullOrWhiteSpace(source.RecordId) || string.IsNullOrWhiteSpace(source.Version) => "memory.source_incomplete",
        _ when source.Module.Length > 64 || source.RecordId.Length > 128 || source.Version.Length > 64 => "memory.source_too_long",
        _ => null,
    };
}
