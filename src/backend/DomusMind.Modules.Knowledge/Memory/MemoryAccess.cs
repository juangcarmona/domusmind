using System.Linq.Expressions;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Memory;

/// <summary>Who may read an entry, when it has expired and how a stored entry becomes the view a reader gets.</summary>
internal static class MemoryAccess
{
    /// <summary>A private note is readable by its owner only. Any other entry is readable by its owner, its named audience or, for the household audience, any actor.</summary>
    public static Expression<Func<MemoryEntry, bool>> ReadableBy(string actor) =>
        e => e.Owner == actor
             || (e.Type != MemoryTypes.PrivateNote && (e.Audience == actor || e.Audience == MemoryActors.Household));

    public static bool MayRead(MemoryEntry entry, string actor) =>
        entry.Owner == actor
        || (entry.Type != MemoryTypes.PrivateNote && (entry.Audience == actor || entry.Audience == MemoryActors.Household));

    public static bool IsExpired(MemoryEntry entry, DateTimeOffset now) => entry.ExpiresAt is { } end && end <= now;

    public static Task<int> PurgeExpiredAsync(KnowledgeDbContext db, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.MemoryEntries.Where(e => e.ExpiresAt != null && e.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

    /// <summary>The body is withheld while the entry is to be checked again: such an entry is not usable.</summary>
    public static MemoryView ToView(MemoryEntry e) => new(
        e.Id.Value, e.Type, e.Owner, e.Audience, e.State, e.Version,
        e.SourceModule is null ? null : new MemorySourceRef(e.SourceModule, e.SourceRecordId!, e.SourceVersion!),
        e.CreatedAt, e.ExpiresAt ?? DateTimeOffset.MaxValue, e.AcceptedVersion, e.AcceptedBy,
        e.State == MemoryEntryStates.CheckAgain ? null : e.Body);
}
