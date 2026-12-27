using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ReviewHomeCatalogue
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPut("/homes/{connectionId:guid}/catalogue/review",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(connectionId, body.ObservedDefinitionHash, body.ExpectedRevision), ct);
                    return Results.NoContent();
                }));

    internal sealed record Body(string? ObservedDefinitionHash, long? ExpectedRevision);
    internal sealed record Command(Guid ConnectionId, string? ObservedDefinitionHash, long? ExpectedRevision) : ICommand<Done>;

    internal sealed class Handler(HomeOperatorChanges changes) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, cancellationToken);
            const string definition = HomeOperatorChanges.CatalogueDefinition;
            if (command.ObservedDefinitionHash != definition)
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            var catalogue = home.Operations.SingleOrDefault(x => x.Key == HomeOperatorChanges.Catalogue);
            if (catalogue?.ObservedDefinitionHash != definition)
                home.ObserveOperation(HomeOperatorChanges.Catalogue, definition, verified: false);
            home.ReviewOperation(HomeOperatorChanges.Catalogue, definition);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
