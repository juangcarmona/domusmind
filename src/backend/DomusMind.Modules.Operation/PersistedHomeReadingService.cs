using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>The account that asks and the household it asks for. The grant decides what that account may read.</summary>
internal sealed record HomeCaller(Guid FamilyId, Guid UserId);

// The caller supplies a current member grant decision for one home: linked to the household and the home opened to it.
internal interface IHomeMemberReadGrant
{
    Task<bool> IsAllowedAsync(HomeCaller caller, Guid homeId, CancellationToken cancellationToken);
}

internal sealed class PersistedHomeReadingService(
    Func<OperationDbContext> contextFactory,
    IHomeReadingAdapter adapter,
    IHomeMemberReadGrant grant,
    TimeProvider time)
{
    public async Task<HomeReadResult> ReadAsync(HomeCaller caller, Guid? homeId, string? room, string? kind, CancellationToken cancellationToken, string? homeName = null, string? entityId = null, Guid? connectionId = null)
    {
        if (caller.UserId == Guid.Empty || caller.FamilyId == Guid.Empty || (entityId is null && (string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(kind))))
            return new(HomeReadStatus.Unavailable);

        await using var db = contextFactory();
        var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities)
            .Include(x => x.Operations).Where(x => x.AssignedFamilyId == caller.FamilyId && x.OpenedToFamily && x.OpenedFamilyId == caller.FamilyId)
            .Where(x => !homeId.HasValue || x.HomeId == homeId.Value)
            .Where(x => !connectionId.HasValue || x.Id == connectionId.Value).ToListAsync(cancellationToken);
        var matches = connections.Where(c => homeName is null || string.Equals(c.Name, homeName, StringComparison.OrdinalIgnoreCase))
            .SelectMany(connection => connection.Entities
            .Where(entity => entity.Present && entity.Classified && !entity.Restricted &&
                Matches(entity, room, kind, entityId))
            .Select(entity => (Connection: connection, Entity: entity)))
            .Where(match => CanRead(match.Connection) && adapter.SupportsEntity(match.Entity.EntityId)).ToArray();
        var allowed = new List<(HomeAssistantConnection Connection, HomeAssistantEntity Entity)>();
        foreach (var match in matches)
            if (await grant.IsAllowedAsync(caller, match.Connection.HomeId, cancellationToken)) allowed.Add(match);
        if (allowed.Count == 0) return new(HomeReadStatus.Unavailable);
        var disclosure = allowed.Select(match => new HomeReadRevision(match.Connection.Id, match.Connection.Revision)).Distinct().ToArray();
        if (allowed.Count > 1)
            return await IsDisclosureCurrentAsync(caller, disclosure, cancellationToken)
                ? new(HomeReadStatus.Ambiguous, Homes: [.. allowed.Select(x => x.Connection.Name).Distinct(StringComparer.Ordinal)],
                    Disclosure: disclosure)
                : new(HomeReadStatus.Unavailable);

        var selected = allowed[0];
        HomeObservation? observation = null;
        var unreachable = false;
        try { observation = await adapter.ReadAsync(selected.Connection.Id, selected.Entity.EntityId, cancellationToken); }
        catch (HttpRequestException) { unreachable = true; }

        // Reading crosses an external boundary. A separate context sees any committed revocation before release.
        if (!await grant.IsAllowedAsync(caller, selected.Connection.HomeId, cancellationToken) ||
            !await IsDisclosureCurrentAsync(caller, disclosure, cancellationToken))
            return new(HomeReadStatus.Unavailable);
        if (unreachable)
            return new(HomeReadStatus.Unavailable, Unreachable: true, Disclosure: disclosure);
        if (observation is null || observation.Source != selected.Entity.EntityId || observation.ObservedAt > time.GetUtcNow())
            return new(HomeReadStatus.Unavailable);
        return new(HomeReadStatus.Available, observation.Value, observation.Unit, observation.Source,
            observation.ObservedAt, time.GetUtcNow() - observation.ObservedAt, selected.Connection.Name, selected.Entity.Room, selected.Entity.Kind,
            Disclosure: disclosure);
    }

    internal async Task<bool> IsDisclosureCurrentAsync(HomeCaller caller, IReadOnlyList<HomeReadRevision> disclosure, CancellationToken cancellationToken)
    {
        if (caller.FamilyId == Guid.Empty || caller.UserId == Guid.Empty || disclosure.Count == 0) return false;

        // Entity classification, restriction and operation review all advance the aggregate revision.
        var ids = disclosure.Select(proof => proof.ConnectionId).ToArray();
        await using var db = contextFactory();
        var current = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Operations)
            .Where(x => ids.Contains(x.Id) && x.AssignedFamilyId == caller.FamilyId
                && x.OpenedToFamily && x.OpenedFamilyId == caller.FamilyId)
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        return disclosure.All(proof => current.TryGetValue(proof.ConnectionId, out var home)
            && home.Revision == proof.Revision && CanRead(home));
    }

    internal static bool Matches(HomeAssistantEntity entity, string? room, string? kind, string? entityId) =>
        (entityId is null || string.Equals(entity.EntityId, entityId, StringComparison.Ordinal))
        && (room is null || string.Equals(entity.Room, room, StringComparison.OrdinalIgnoreCase))
        && (kind is null || string.Equals(entity.Kind, kind, StringComparison.OrdinalIgnoreCase));

    internal bool CanRead(HomeAssistantConnection home) =>
        adapter.IsConfigured(home.Id) && home.CanUse("read-state", adapter.RequiredDefinition);
}
