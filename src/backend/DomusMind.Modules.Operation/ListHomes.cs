using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Lists the homes a household manager can open or has opened, with the disclosure they must read first and the known
/// sensors and devices of each home (BR-HOME-ACCESS). A home opened to another household is not listed.
/// </summary>
internal static class ListHomes
{
    public static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapGet("/", (Guid familyId, ICurrentUser user, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
                Results.Ok(await dispatcher.Dispatch(new Query(familyId, user.UserId ?? Guid.Empty), cancellationToken))));

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<Response>;

    internal sealed record DisclosureModel(string Revision, IReadOnlyList<string> Statements);

    internal sealed record EntityModel(string EntityId, string? Room, string? Kind, bool Classified, bool Restricted, bool SecurityDevice, bool Readable, bool ReadableWhenOpened, string? Reason, bool Snapshot, bool SnapshotWhenOpened, IReadOnlyList<ActionModel> Actions, bool CanBatchClassify, bool CanEditClassificationInBatch);

    internal sealed record ActionModel(string Verb, bool Available, string? Reason);

    internal sealed record HomeModel(Guid Id, Guid HomeId, string Name, bool OpenedToFamily, long Revision, IReadOnlyList<EntityModel> Entities, bool DisclosureCurrent);

    internal sealed record Response(DisclosureModel Disclosure, IReadOnlyList<HomeModel> Homes);

    internal sealed class Handler(OperationDbContext db, IHomeMembers members, IHomeReadingAdapter reading, IHomeActionAdapter actions,
        IHouseholdProposalAdmission admission) : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var member = await members.FindLinkedAsync(query.FamilyId, query.UserId, cancellationToken);
            if (member is not { IsManager: true }) throw new OperationException(OperationCodes.NotAManager);

            var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
                .Where(x => x.AssignedFamilyId == query.FamilyId).OrderBy(x => x.Name).ToListAsync(cancellationToken);
            var proposalsOpen = await admission.IsOpenAsync(query.FamilyId, cancellationToken);
            var homes = connections.Select(connection =>
            {
                var opened = connection.OpenedToFamily && connection.OpenedFamilyId == query.FamilyId;
                var configured = connection.Configured && reading.IsConfigured(connection.Id);
                var reviewed = connection.CanUse("read-state", reading.RequiredDefinition);
                var cameraConsent = HomeCameraAccess.HasConsent(connection, query.FamilyId);
                var cameraReady = connection.CanUse(HomeCameraAccess.Operation, HomeCameraAccess.Definition);
                var entities = connection.Entities.Select(entity =>
                    Coverage(entity, connection, opened, configured, reviewed, cameraReady, cameraConsent, proposalsOpen));
                return new HomeModel(connection.Id, connection.HomeId, connection.Name, opened, connection.Revision, [.. entities], connection.OpenedDisclosureRevision == HomeDisclosure.Revision);
            }).ToArray();
            return new Response(new DisclosureModel(HomeDisclosure.Revision, HomeDisclosure.Statements), homes);
        }

        private EntityModel Coverage(HomeAssistantEntity entity, HomeAssistantConnection connection, bool opened, bool configured,
            bool reviewed, bool cameraReady, bool cameraConsent, bool proposalsOpen)
        {
            var reason = entity.Reason(configured, connection.Enabled);
            if (HomeAssistantReadTransport.IsCameraEntity(entity.EntityId))
            {
                var ready = reason is null && cameraReady;
                return new EntityModel(entity.EntityId, entity.Room, entity.Kind, entity.Classified, entity.Restricted,
                    entity.IsSecurity, false, false, reason ?? (!cameraReady ? "Camera operation unavailable" : !cameraConsent ? "Camera opening consent required" : null),
                    ready && cameraConsent, ready, [], entity.CanBatchClassify, entity.CanEditClassificationInBatch);
            }

            if (reason is null && !reading.SupportsEntity(entity.EntityId))
                reason = "Entity reading unsupported";
            if (reason is null && !reviewed)
                reason = "Operation unavailable";

            var readableWhenOpened = reason is null;
            return new EntityModel(entity.EntityId, entity.Room, entity.Kind, entity.Classified, entity.Restricted,
                entity.IsSecurity, opened && readableWhenOpened, readableWhenOpened, reason, false, false,
                ActionCoverage(connection, entity, reason, opened, proposalsOpen), entity.CanBatchClassify, entity.CanEditClassificationInBatch);
        }

        private ActionModel[] ActionCoverage(HomeAssistantConnection connection, HomeAssistantEntity entity,
            string? readReason, bool opened, bool proposalsOpen)
        {
            var result = new List<ActionModel>();
            foreach (var verb in Enum.GetValues<HomeActionVerb>())
            {
                if (actions.OperationFor(entity.EntityId, verb) is not { } operation) continue;
                var reason = readReason;
                if (reason is null && !connection.CanUse(operation.Key, operation.Definition)) reason = "Action service unavailable";
                if (reason is null && !opened) reason = "Household access closed";
                if (reason is null && !proposalsOpen) reason = "Household agents stopped";
                result.Add(new ActionModel(verb.ToString(), reason is null, reason));
            }
            return [.. result];
        }
    }
}
