using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed class HomeReferenceTargets(OperationDbContext db, IHomeReadingAdapter adapter, IHomeConversations conversations)
    : IHomeReferenceTargets
{
    public Task<HomeReferenceTarget?> FindUniqueAsync(Guid family, Guid account, string kind, string home, CancellationToken ct) =>
        FindAsync(family, account, kind, query => query.Where(connection => connection.Name.ToUpper() == home.ToUpper()), null, ct);

    public Task<HomeReferenceTarget?> FindCurrentAsync(Guid family, Guid account, Guid connection, string entityId, string kind, CancellationToken ct) =>
        FindAsync(family, account, kind, query => query.Where(home => home.Id == connection), entityId, ct);

    private async Task<HomeReferenceTarget?> FindAsync(Guid family, Guid account, string kind,
        Func<IQueryable<HomeAssistantConnection>, IQueryable<HomeAssistantConnection>> filter, string? entityId, CancellationToken ct)
    {
        var opened = db.HomeAssistantConnections.AsNoTracking().Include(home => home.Entities).Include(home => home.Operations)
            .Where(home => home.AssignedFamilyId == family && home.OpenedToFamily && home.OpenedFamilyId == family);
        var homes = await filter(opened).ToListAsync(ct);
        var matches = homes
            .Where(home => adapter.IsConfigured(home.Id) && home.CanUse("read-state", adapter.RequiredDefinition))
            .SelectMany(home => home.Entities.Where(entity => entity is { Present: true, Classified: true, Restricted: false }
                && adapter.SupportsEntity(entity.EntityId) && PersistedHomeReadingService.Matches(entity, null, kind, entityId))
                .Select(entity => (Home: home, Entity: entity)))
            .Take(2).ToArray();
        if (matches is not [var match]) return null;

        var asker = new HomeAsker(family, account, HomeChannel.WebChats);
        if (!await conversations.IsDisclosureCurrentAsync(asker, [new(match.Home.Id, match.Home.Revision)], ct))
            return null;

        return new(match.Home.Id, match.Home.Name, match.Entity.EntityId);
    }
}
