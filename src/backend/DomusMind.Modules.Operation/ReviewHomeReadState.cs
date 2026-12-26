using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>The operator reviews the exact state-read definition. Review does not verify connectivity or enable a connection.</summary>
internal static class ReviewHomeReadState
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPut("/homes/{connectionId:guid}/read-state/review",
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
            var proposed = command.ObservedDefinitionHash;
            var state = home.Operations.SingleOrDefault(x => x.Key == HomeOperatorChanges.ReadState);
            if (!string.Equals(proposed, HomeOperatorChanges.ReadStateDefinition, StringComparison.Ordinal)
                || !string.Equals(state?.ObservedDefinitionHash, proposed, StringComparison.Ordinal))
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            home.ReviewOperation(HomeOperatorChanges.ReadState, proposed!);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
