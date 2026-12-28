using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class DiscoverHomeCatalogue
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPost("/homes/{connectionId:guid}/catalogue/discover",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () => Results.Ok(await dispatcher.Dispatch(new Command(connectionId, body.ExpectedRevision), ct))));

    internal sealed record Body(long? ExpectedRevision);
    internal sealed record Command(Guid ConnectionId, long? ExpectedRevision) : ICommand<Response>;
    internal sealed record Response(bool Verified, IReadOnlyCollection<string> EntityIds);

    internal sealed class Handler(HomeOperatorChanges changes, HomeAssistantReadTransport transport, IHomeDiscoveryAdapter discovery)
        : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, cancellationToken);
            const string definition = HomeOperatorChanges.CatalogueDefinition;
            var catalogue = home.Operations.SingleOrDefault(x => x.Key == HomeOperatorChanges.Catalogue);
            if (catalogue is not { Authorized: true, ReviewedDefinitionHash: definition, ObservedDefinitionHash: definition })
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);
            if (!home.Configured || !transport.IsConfigured(home.Id))
                throw new OperationException(OperationCodes.HomeConfigurationMissing);

            // This operator preflight can run before enablement. It grants no ability to read an entity's state.
            IReadOnlyCollection<string>? entityIds;
            try { entityIds = await discovery.DiscoverAsync(home.Id, cancellationToken); }
            catch (HttpRequestException) { entityIds = null; }

            var verified = entityIds is not null;
            if (verified)
                home.ObserveEntities(entityIds!);
            home.ObserveOperation(HomeOperatorChanges.Catalogue, definition, verified);
            // The aggregate revision prevents returning or saving a catalogue after an in-flight authority change.
            await changes.SaveAsync(cancellationToken);
            return new Response(verified, entityIds ?? []);
        }
    }
}
