using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

// Households see only their own homes. Managers can also see assigned connections with access still closed.
internal static class ListHomeDirectory
{
    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<HomeDirectoryModel?>;

    internal sealed class Handler(OperationDbContext db, IHomeMembers members, HomeAssistantReadTransport transport)
        : IQueryHandler<Query, HomeDirectoryModel?>
    {
        public async Task<HomeDirectoryModel?> Handle(Query query, CancellationToken ct)
        {
            var member = await members.FindLinkedAsync(query.FamilyId, query.UserId, ct);
            if (member is null) return null;

            var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
                .Where(x => x.AssignedFamilyId == query.FamilyId &&
                    (member.IsManager || x.OpenedToFamily && x.OpenedFamilyId == query.FamilyId))
                .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
            return new HomeDirectoryModel(member.IsManager, connections.GroupBy(x => x.HomeId)
                .Select(group => Describe(group, query.FamilyId, member.IsManager)).ToArray());
        }

        private HomeDirectoryEntryModel Describe(IGrouping<Guid, HomeAssistantConnection> home, Guid familyId, bool manager)
        {
            var connections = home.Select(connection =>
            {
                var ready = connection.Configured && transport.IsConfigured(connection.Id);
                var opened = connection.OpenedToFamily && connection.OpenedFamilyId == familyId;
                var status = !ready ? "disconnected" : !connection.Enabled ? "setup" : !opened ? "closed" : "connected";
                return (Connection: connection, Ready: ready && opened && connection.Enabled, Status: status);
            }).ToArray();

            var devices = connections.Where(item => item.Ready).SelectMany(item =>
            {
                var connection = item.Connection;
                var canRead = connection.CanUse("read-state", transport.RequiredDefinition);
                var canViewCameras = HomeCameraAccess.HasConsent(connection, familyId)
                    && connection.CanUse(HomeCameraAccess.Operation, HomeCameraAccess.Definition);
                return connection.Entities
                    .Where(entity => entity is { Present: true, Classified: true, Restricted: false, Room: not null })
                    .Select(entity => (Room: entity.Room!, Camera: HomeAssistantReadTransport.IsCameraEntity(entity.EntityId),
                        Device: new HomeDirectoryDeviceModel(connection.Id, entity.EntityId, entity.Kind)))
                    .Where(entity => entity.Camera ? canViewCameras : canRead && transport.SupportsEntity(entity.Device.EntityId));
            }).ToArray();

            var status = connections.Any(x => x.Ready) ? "connected"
                : connections.Any(x => x.Status == "closed") ? "closed"
                : connections.Any(x => x.Status == "setup") ? "setup" : "disconnected";
            var ids = connections.Where(x => manager || x.Ready).Select(x => x.Connection.Id).ToArray();
            var rooms = devices.GroupBy(x => x.Room, StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
                .Select(group => new HomeDirectoryRoomModel(group.Key, group.Count(),
                    group.Select(entity => entity.Device).OrderBy(device => device.EntityId, StringComparer.Ordinal).ToArray())).ToArray();
            return new HomeDirectoryEntryModel(home.Key, home.First().Name, status, ids, rooms, devices.Any(x => x.Camera));
        }
    }
}
