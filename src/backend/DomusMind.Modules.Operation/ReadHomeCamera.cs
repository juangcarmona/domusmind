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

/// <summary>Delivers an on-demand image directly to the currently linked member. There is no agent or model route.</summary>
internal static class ReadHomeCamera
{
    internal static void MapEndpoints(RouteGroupBuilder homes)
    {
        homes.MapGet("/cameras", (Guid familyId, HttpContext http, ICurrentUser user, IQueryDispatcher dispatcher, CancellationToken ct) =>
            OperationHttp.Run(async () =>
            {
                PrivateResponse(http);
                if (AgentWorkAccess.SubjectOf(http.User) is not null) return Results.NotFound();
                return Results.Ok(await dispatcher.Dispatch(new List(familyId, user.UserId ?? Guid.Empty), ct));
            }))
            .Produces<IReadOnlyList<CameraModel>>()
            .Produces(StatusCodes.Status404NotFound);

        homes.MapPost("/{connectionId:guid}/cameras/{entityId}/snapshot",
            (Guid familyId, Guid connectionId, string entityId, HttpContext http, ICurrentUser user, IQueryDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    PrivateResponse(http);
                    if (AgentWorkAccess.SubjectOf(http.User) is not null) return Results.NotFound();
                    var image = await dispatcher.Dispatch(new Snapshot(familyId, user.UserId ?? Guid.Empty, connectionId, entityId), ct);
                    return Results.Bytes(image.Content, image.ContentType);
                }))
            .Produces(StatusCodes.Status200OK, contentType: "image/jpeg", additionalContentTypes: ["image/png"])
            .Produces(StatusCodes.Status404NotFound);
    }

    private static void PrivateResponse(HttpContext http)
    {
        http.Response.Headers.CacheControl = "private, no-store";
        http.Response.Headers.XContentTypeOptions = "nosniff";
    }

    internal sealed record List(Guid Household, Guid User) : IQuery<IReadOnlyList<CameraModel>>;
    internal sealed record Snapshot(Guid Household, Guid User, Guid Connection, string Entity) : IQuery<HomeCameraImage>;
    internal sealed record CameraModel(Guid ConnectionId, string Home, string EntityId, string Room);

    internal sealed class Handler(OperationDbContext db, IHomeMembers members, HomeAssistantReadTransport transport)
        : IQueryHandler<List, IReadOnlyList<CameraModel>>, IQueryHandler<Snapshot, HomeCameraImage>
    {
        public async Task<IReadOnlyList<CameraModel>> Handle(List query, CancellationToken ct)
        {
            await RequireLinkedAsync(query.Household, query.User, ct);
            var homes = await Connections(query.Household).OrderBy(home => home.Name).ToListAsync(ct);
            return [.. homes.Where(home => CanRead(home, query.Household)).SelectMany(home =>
                home.Entities.Where(HomeCameraAccess.SnapshotEligible).OrderBy(entity => entity.EntityId)
                    .Select(entity => new CameraModel(home.Id, home.Name, entity.EntityId, entity.Room!)))];
        }

        public async Task<HomeCameraImage> Handle(Snapshot query, CancellationToken ct)
        {
            if (!HomeAssistantReadTransport.IsCameraEntity(query.Entity)) throw Unavailable();
            await RequireLinkedAsync(query.Household, query.User, ct);
            var home = await FindHomeAsync(query, ct);
            if (!IsEligible(home, query)) throw Unavailable();

            var image = await transport.ReadSnapshotAsync(query.Connection, query.Entity, ct);
            if (image is null) throw Unavailable();
            // The body is still in memory. A close, restriction, re-review or membership change discards it.
            await RequireLinkedAsync(query.Household, query.User, ct);
            var current = await FindHomeAsync(query, ct);
            if (current?.Revision != home!.Revision || !IsEligible(current, query)) throw Unavailable();
            return image;
        }

        private IQueryable<HomeAssistantConnection> Connections(Guid household) =>
            db.HomeAssistantConnections.AsNoTracking().Include(home => home.Entities).Include(home => home.Operations)
                .Where(home => home.AssignedFamilyId == household && home.OpenedFamilyId == household && home.Enabled && home.Configured);

        private Task<HomeAssistantConnection?> FindHomeAsync(Snapshot query, CancellationToken ct) =>
            Connections(query.Household).SingleOrDefaultAsync(home => home.Id == query.Connection, ct);

        private bool CanRead(HomeAssistantConnection home, Guid household) =>
            HomeCameraAccess.HasConsent(home, household) && transport.IsConfigured(home.Id)
            && home.CanUse(HomeCameraAccess.Operation, HomeCameraAccess.Definition);

        private bool IsEligible(HomeAssistantConnection? home, Snapshot query) => home is not null && CanRead(home, query.Household)
            && home.Entities.Any(entity => entity.EntityId == query.Entity && HomeCameraAccess.SnapshotEligible(entity));

        private async Task RequireLinkedAsync(Guid household, Guid user, CancellationToken ct)
        {
            if (user == Guid.Empty || await members.FindLinkedAsync(household, user, ct) is null) throw Unavailable();
        }

        private static OperationException Unavailable() => new(OperationCodes.HomeEntityNotFound);
    }
}
