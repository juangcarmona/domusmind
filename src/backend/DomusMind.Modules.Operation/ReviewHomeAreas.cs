using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ReviewHomeAreas
{
    internal const string Operation = "area-preview";
    internal const string Definition = "home-assistant-websocket-area-registry-v1";
    internal const string LabelsOperation = "area-display-labels";
    internal const string LabelsDefinition = "home-assistant-websocket-area-display-labels-v1";

    internal static void MapEndpoint(RouteGroupBuilder operators)
    {
        operators.MapPut("/homes/{connectionId:guid}/areas/review",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(connectionId, body.ObservedDefinitionHash, body.ExpectedRevision), ct);
                    return Results.NoContent();
                }));
        operators.MapPut("/homes/{connectionId:guid}/areas/labels/review",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(connectionId, body.ObservedDefinitionHash, body.ExpectedRevision, IncludeLabels: true), ct);
                    return Results.NoContent();
                }));
    }

    internal sealed record Body(string? ObservedDefinitionHash, long? ExpectedRevision);
    internal sealed record Command(Guid ConnectionId, string? ObservedDefinitionHash, long? ExpectedRevision, bool IncludeLabels = false) : ICommand<Done>;

    internal static bool Reviewed(Domain.HomeAssistantConnection home, string operation, string definition) =>
        home.Operations.Any(x => x.Key == operation && x.Authorized &&
            x.ObservedDefinitionHash == definition && x.ReviewedDefinitionHash == definition);

    internal sealed class Handler(HomeOperatorChanges changes) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, cancellationToken);
            var operation = command.IncludeLabels ? LabelsOperation : Operation;
            var definition = command.IncludeLabels ? LabelsDefinition : Definition;
            if (command.ObservedDefinitionHash != definition || command.IncludeLabels && !Reviewed(home, Operation, Definition))
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            home.ObserveOperation(operation, definition, verified: false);
            home.ReviewOperation(operation, definition);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
