using DomusMind.Agents.Contracts;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.RememberedFacts;

internal sealed class HomeReferenceFacts(
    KnowledgeDbContext db, IHomeReferenceTargets homes, IRemovalLedger removals, IKnowledgeReadGate gate, TimeProvider clock)
    : IRememberedHomeReadTarget
{
    internal async Task<HomeReferenceToolResponse> RememberAsync(PrivateAgentRequest request, CancellationToken ct)
    {
        if (HomeReferenceStatements.HomeName(request.Text) is not { } home) return new("explicit_statement_required");
        if (!await gate.IsOpenAsync(ct)) return new("unavailable");

        if (await homes.FindUniqueAsync(request.FamilyId, request.AccountId, Boiler, home, ct) is not { } target)
            return new("unresolved");
        if (await WasRemovedAsync(request.RequestId, ct))
            return new("withdrawn");

        var now = clock.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO knowledge.remembered_home_references
                ("Id", "FamilyId", "AccountId", "Kind", "ConnectionId", "EntityId", "ConfirmedAt")
            VALUES ({request.RequestId}, {request.FamilyId}, {request.AccountId}, {Boiler}, {target.ConnectionId}, {target.EntityId}, {now})
            ON CONFLICT DO NOTHING
            """, ct);

        var existing = await For(request.FamilyId, request.AccountId).SingleOrDefaultAsync(fact => fact.Kind == Boiler, ct);
        if (existing is null || await WasRemovedAsync(existing.Id, ct)) return new("withdrawn");
        if (existing.ConnectionId != target.ConnectionId || existing.EntityId != target.EntityId)
            return new("conflict");

        if (existing.Id != request.RequestId && await For(request.FamilyId, request.AccountId)
                .Where(fact => fact.Id == existing.Id && fact.ConfirmedAt <= now)
                .ExecuteUpdateAsync(setters => setters.SetProperty(fact => fact.ConfirmedAt, now), ct) == 0)
            return new("withdrawn");

        return new("remembered", target.Home);
    }

    internal async Task<HomeReferenceToolResponse> RecallAsync(PrivateAgentRequest request, CancellationToken ct)
    {
        if (!await gate.IsOpenAsync(ct)) return new("unavailable");
        var fact = await For(request.FamilyId, request.AccountId).SingleOrDefaultAsync(fact => fact.Kind == Boiler, ct);
        if (fact is null
            || await CurrentAsync(fact, ct) is not { } target
            || await WasRemovedAsync(fact.Id, ct))
            return new("missing");
        return fact.ConfirmedAt <= clock.GetUtcNow().AddYears(-1)
            ? new("confirmation_required")
            : new("found", target.Home, fact.Id);
    }

    public async Task<HomeReferenceTarget?> ResolveAsync(Guid family, Guid account, Guid reference, CancellationToken ct)
    {
        if (!await gate.IsOpenAsync(ct)) return null;
        var cutoff = clock.GetUtcNow().AddYears(-1);
        var fact = await For(family, account).SingleOrDefaultAsync(entry => entry.Id == reference && entry.ConfirmedAt > cutoff, ct);
        if (fact is null || await CurrentAsync(fact, ct) is not { } target || await WasRemovedAsync(fact.Id, ct))
            return null;
        return target;
    }

    internal async Task<IReadOnlyList<RememberedHomeReferenceView>?> ListAsync(Guid family, Guid account, CancellationToken ct)
    {
        if (!await gate.IsOpenAsync(ct)) return null;
        var entries = await For(family, account).OrderBy(fact => fact.Kind).ToListAsync(ct);
        var visible = new List<RememberedHomeReferenceView>();
        foreach (var fact in entries)
        {
            var target = await CurrentAsync(fact, ct);
            if (await WasRemovedAsync(fact.Id, ct)) continue;
            visible.Add(new(fact.Id, fact.Kind, target?.Home, fact.ConfirmedAt));
        }

        return visible;
    }

    internal async Task<bool> RemoveAsync(Guid family, Guid account, Guid id, CancellationToken ct)
    {
        var fact = For(family, account).Where(item => item.Id == id);
        if (!await fact.AnyAsync(ct)) return false;
        await removals.RecordAsync(new(RememberedHomeReference.RemovalKind, id.ToString("D"), RemovalReasons.Withdrawn, true), ct);
        await fact.ExecuteDeleteAsync(ct);
        return true;
    }

    private IQueryable<RememberedHomeReference> For(Guid family, Guid account) =>
        db.Set<RememberedHomeReference>().AsNoTracking()
            .Where(fact => fact.FamilyId == family && fact.AccountId == account);

    private Task<HomeReferenceTarget?> CurrentAsync(RememberedHomeReference fact, CancellationToken ct) =>
        homes.FindCurrentAsync(fact.FamilyId, fact.AccountId, fact.ConnectionId, fact.EntityId, fact.Kind, ct);

    private async Task<bool> WasRemovedAsync(Guid id, CancellationToken ct) =>
        (await removals.ReadSourceAsync(RememberedHomeReference.RemovalKind, id.ToString("D"), ct)).Count != 0;

    private const string Boiler = "boiler";

}

internal sealed record RememberedHomeReferenceView(Guid Id, string Kind, string? Home, DateTimeOffset ConfirmedAt);
