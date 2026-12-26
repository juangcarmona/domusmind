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
    internal sealed record ReadStateModel(bool Authorized, bool Verified, string? ObservedDefinitionHash, string? ReviewedDefinitionHash);
    internal sealed record HomeModel(Guid Id, Guid HomeId, string Name, bool Configured, bool Enabled, Guid? AssignedFamilyId,
        long Revision, ReadStateModel ReadState);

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
                var configured = home.Configured && transport.IsConfigured(home.Id);
                return new HomeModel(home.Id, home.HomeId, home.Name, configured, home.Enabled, home.AssignedFamilyId, home.Revision,
                    new ReadStateModel(state?.Authorized ?? false, configured && (state?.Verified ?? false),
                        state?.ObservedDefinitionHash, state?.ReviewedDefinitionHash));
            })];
        }
    }
}
