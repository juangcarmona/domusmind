using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

// The caller supplies a current member grant decision, including its conversation audience.
internal interface IHomeMemberReadGrant
{
    Task<bool> IsAllowedAsync(Guid memberId, Guid homeId, CancellationToken cancellationToken);
}

internal sealed class PersistedHomeReadingService(
    Func<OperationDbContext> contextFactory,
    IHomeReadingAdapter adapter,
    IHomeMemberReadGrant grant,
    TimeProvider time)
{
    public async Task<HomeReadResult> ReadAsync(Guid memberId, Guid? homeId, string room, string kind, CancellationToken cancellationToken)
    {
        if (memberId == Guid.Empty || string.IsNullOrWhiteSpace(room) || string.IsNullOrWhiteSpace(kind))
            return new(HomeReadStatus.Unavailable);

        await using var db = contextFactory();
        var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities)
            .Include(x => x.Operations).Where(x => !homeId.HasValue || x.HomeId == homeId.Value)
            .ToListAsync(cancellationToken);
        var matches = connections.SelectMany(connection => connection.Entities
            .Where(entity => entity.Present && entity.Classified && !entity.Restricted &&
                string.Equals(entity.Room, room, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(entity.Kind, kind, StringComparison.OrdinalIgnoreCase))
            .Select(entity => (Connection: connection, Entity: entity)))
            .Where(match => match.Connection.OpenedToFamily && match.Connection.CanUse("read-state")).ToArray();
        var allowed = new List<(HomeAssistantConnection Connection, HomeAssistantEntity Entity)>();
        foreach (var match in matches)
            if (await grant.IsAllowedAsync(memberId, match.Connection.HomeId, cancellationToken)) allowed.Add(match);
        if (allowed.Count > 1) return new(HomeReadStatus.Ambiguous);
        if (allowed.Count == 0) return new(HomeReadStatus.Unavailable);
        var selected = allowed[0];

        HomeObservation? observation;
        try { observation = await adapter.ReadAsync(selected.Connection.Id, selected.Entity.EntityId, cancellationToken); }
        catch (HttpRequestException) { return new(HomeReadStatus.Unavailable); }

        // A separate context sees revocation committed while the external read was in flight.
        await using var currentDb = contextFactory();
        var current = await currentDb.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities)
            .Include(x => x.Operations).SingleOrDefaultAsync(x => x.Id == selected.Connection.Id, cancellationToken);
        var entityCurrent = current?.Entities.Any(x => x.EntityId == selected.Entity.EntityId && x.Present && x.Classified && !x.Restricted &&
            x.Room == selected.Entity.Room && x.Kind == selected.Entity.Kind) == true;
        if (current is null || current.Revision != selected.Connection.Revision || !current.OpenedToFamily || !current.CanUse("read-state") || !entityCurrent ||
            !await grant.IsAllowedAsync(memberId, current.HomeId, cancellationToken) || observation is null ||
            observation.Source != selected.Entity.EntityId || observation.ObservedAt > time.GetUtcNow())
            return new(HomeReadStatus.Unavailable);
        return new(HomeReadStatus.Available, observation.Value, observation.Unit, observation.Source,
            observation.ObservedAt, time.GetUtcNow() - observation.ObservedAt);
    }
}
