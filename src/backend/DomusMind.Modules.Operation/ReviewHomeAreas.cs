using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ReviewHomeAreas
{
    internal const string Operation = "area-preview";
    internal const string Definition = "home-assistant-websocket-area-registry-v1";

    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPut("/homes/{connectionId:guid}/areas/review",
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
            if (command.ObservedDefinitionHash != Definition)
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            home.ObserveOperation(Operation, Definition, verified: false);
            home.ReviewOperation(Operation, Definition);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
