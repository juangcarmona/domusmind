using System.Text;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.RememberedFacts;

internal sealed class RememberedFactReader(KnowledgeDbContext db, IRemovalLedger ledger, IKnowledgeReadGate gate, TimeProvider clock)
    : IRememberedFactEvidence
{
    internal async Task<FactLookup?> FindAsync(RememberedFactAudience audience, string query, CancellationToken ct)
    {
        if (!await gate.IsOpenAsync(ct)) return null;
        var terms = query.Normalize(NormalizationForm.FormKC).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(term => term.Trim('.', ',', '?', '¿', '!', '¡')).Where(term => term.Length >= 3).Distinct(StringComparer.OrdinalIgnoreCase).Take(8);
        var patterns = terms.Select(term => "%" + Escape(term) + "%").ToArray();
        if (patterns.Length == 0) return new(new([], false), []);

        var now = clock.GetUtcNow();
        var rows = await Scoped(audience, now)
            .Where(fact => patterns.Any(pattern => EF.Functions.ILike(fact.Topic, pattern, "\\")))
            .OrderByDescending(fact => fact.ConfirmedAt).ThenBy(fact => fact.Id).Take(12).ToListAsync(ct);
        var removed = await RemovedAsync(ct);
        rows.RemoveAll(fact => removed.Contains(fact.Id));
        var visible = rows.Where(fact => fact.ConfirmedAt > now.AddYears(-1)).Take(6).ToArray();
        return new(new(visible.Select(fact => new RememberedFactToolItem(fact.Statement)).ToArray(),
                rows.Any(fact => fact.ConfirmedAt <= now.AddYears(-1))),
            visible.Select(fact => new RememberedFactVersion(fact.Id, fact.ConfirmedAt)).ToArray());
    }

    public async Task<bool> HasFamilyFactsAsync(Guid family, CancellationToken ct) =>
        await gate.IsOpenAsync(ct) && await Scoped(new(family, null), clock.GetUtcNow()).AnyAsync(ct);

    public async Task<bool> IsCurrentAsync(RememberedFactAudience audience, IReadOnlyList<RememberedFactVersion> evidence, CancellationToken ct) =>
        await ReadCurrentAsync(audience, evidence, ct) is not null;

    public async Task<IReadOnlyList<string>?> ReadCurrentAsync(RememberedFactAudience audience,
        IReadOnlyList<RememberedFactVersion> evidence, CancellationToken ct)
    {
        if (evidence.Count == 0) return [];
        if (evidence.Count > 6 || !await gate.IsOpenAsync(ct)) return null;
        var ids = evidence.Select(fact => fact.Id).Distinct().ToArray();
        var now = clock.GetUtcNow();
        var cutoff = now.AddYears(-1);
        var rows = await Scoped(audience, now).Where(fact => ids.Contains(fact.Id) && fact.ConfirmedAt > cutoff)
            .Select(fact => new { fact.Id, fact.ConfirmedAt, fact.Statement }).ToDictionaryAsync(fact => fact.Id, ct);
        var removed = await RemovedAsync(ct);
        if (!evidence.All(version => !removed.Contains(version.Id) && rows.TryGetValue(version.Id, out var fact)
            && fact.ConfirmedAt == version.ConfirmedAt))
            return null;
        return ids.Select(id => rows[id].Statement).ToArray();
    }

    private IQueryable<RememberedFact> Scoped(RememberedFactAudience audience, DateTimeOffset now) =>
        db.Set<RememberedFact>().AsNoTracking().Where(fact => fact.FamilyId == audience.FamilyId
            && (fact.Audience == "family" || fact.Audience == "personal" && fact.SpeakerAccountId == audience.PrivateAccountId)
            && (!fact.RequiresConsent || fact.SubjectMemberId != null && fact.ApprovedByAccountId != null)
            && (fact.ExpiresAt == null || fact.ExpiresAt > now));

    private async Task<HashSet<Guid>> RemovedAsync(CancellationToken ct) =>
        (await ledger.ReadKindAsync(RememberedFact.RemovalKind, ct))
            .Select(entry => Guid.TryParse(entry.SourceId, out var fact) ? fact : Guid.Empty).ToHashSet();

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}

internal sealed record FactLookup(RecallRememberedFactsResponse Payload, IReadOnlyList<RememberedFactVersion> Evidence);
