using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Exposes connection state to the operator while keeping private deployment information in infrastructure.</summary>
internal static class ListOperatorHomeConnections
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapGet("/homes", async (IQueryDispatcher dispatcher, CancellationToken ct) =>
            Results.Ok(await dispatcher.Dispatch(new Query(), ct)));

    internal sealed record Query : IQuery<IReadOnlyList<HomeModel>>;
    internal sealed record OperationStateModel(bool Authorized, bool Verified, string? ObservedDefinitionHash, string? ReviewedDefinitionHash);
    internal sealed record AreaReviewModel(bool Authorized, string ObservedDefinitionHash);
    internal sealed record HomeModel(Guid Id, Guid HomeId, string Name, bool Configured, bool Enabled, Guid? AssignedFamilyId,
        long Revision, OperationStateModel ReadState, OperationStateModel Catalogue, OperationStateModel Camera, AreaReviewModel Areas, AreaReviewModel AreaLabels);

    internal sealed class Handler(OperationDbContext db, HomeAssistantReadTransport transport)
        : IQueryHandler<Query, IReadOnlyList<HomeModel>>
    {
        public async Task<IReadOnlyList<HomeModel>> Handle(Query query, CancellationToken cancellationToken)
        {
            var homes = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Operations)
                .OrderBy(x => x.Name).ToListAsync(cancellationToken);
            return [.. homes.Select(home =>
            {
                var state = home.Operations.SingleOrDefault(x => x.Key == HomeOperatorChanges.ReadState);
                var catalogue = home.Operations.SingleOrDefault(x => x.Key == HomeOperatorChanges.Catalogue);
                var camera = home.Operations.SingleOrDefault(x => x.Key == HomeCameraAccess.Operation);
                var areasReviewed = ReviewHomeAreas.Reviewed(home, ReviewHomeAreas.Operation, ReviewHomeAreas.Definition);
                var labelsReviewed = ReviewHomeAreas.Reviewed(home, ReviewHomeAreas.LabelsOperation, ReviewHomeAreas.LabelsDefinition);
                var cameraReviewed = HomeCameraAccess.Reviewed(camera);
                var configured = home.Configured && transport.IsConfigured(home.Id);
                var catalogueReviewed = catalogue is { Authorized: true, ObservedDefinitionHash: HomeOperatorChanges.CatalogueDefinition,
                    ReviewedDefinitionHash: HomeOperatorChanges.CatalogueDefinition };
                return new HomeModel(home.Id, home.HomeId, home.Name, configured, home.Enabled, home.AssignedFamilyId, home.Revision,
                    new OperationStateModel(state?.Authorized ?? false, configured && (state?.Verified ?? false),
                        state?.ObservedDefinitionHash, state?.ReviewedDefinitionHash),
                    new OperationStateModel(catalogueReviewed, configured && catalogueReviewed && catalogue?.Verified == true,
                        HomeOperatorChanges.CatalogueDefinition, catalogue?.ReviewedDefinitionHash),
                    new OperationStateModel(cameraReviewed, configured && cameraReviewed && camera?.Verified == true,
                        HomeCameraAccess.Definition, camera?.ReviewedDefinitionHash),
                    new AreaReviewModel(areasReviewed, ReviewHomeAreas.Definition),
                    new AreaReviewModel(labelsReviewed, ReviewHomeAreas.LabelsDefinition));
            })];
        }
    }
}
