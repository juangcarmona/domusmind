using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>The operator verifies a reviewed state read against one known entity. Only its identity and the result of the check persist.</summary>
internal static class VerifyHomeReadState
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPost("/homes/{connectionId:guid}/read-state/verify",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () => Results.Ok(await dispatcher.Dispatch(new Command(connectionId, body.EntityId, body.ExpectedRevision), ct))));

    internal sealed record Body(string? EntityId, long? ExpectedRevision);
    internal sealed record Command(Guid ConnectionId, string? EntityId, long? ExpectedRevision) : ICommand<Response>;
    internal sealed record Response(bool Verified);

    internal sealed class Handler(HomeOperatorChanges changes, HomeAssistantReadTransport transport, TimeProvider time)
        : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            if (!HomeAssistantReadTransport.IsReadableEntity(command.EntityId))
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, cancellationToken);
            var state = home.Operations.SingleOrDefault(x => x.Key == HomeOperatorChanges.ReadState);
            if (state is not { Authorized: true, ReviewedDefinitionHash: HomeOperatorChanges.ReadStateDefinition,
                ObservedDefinitionHash: HomeOperatorChanges.ReadStateDefinition })
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            HomeObservation? observation = null;
            try
            {
                observation = await transport.ReadAsync(home.Id, command.EntityId!, cancellationToken);
            }
            catch (HttpRequestException)
            {
                // A failed probe withdraws verification, including when a previously working credential has been revoked.
            }

            var verified = observation is not null && observation.ObservedAt <= time.GetUtcNow();
            home.ObserveOperation(HomeOperatorChanges.ReadState, HomeOperatorChanges.ReadStateDefinition, verified);
            if (verified)
                home.ObserveEntity(command.EntityId!);
            await changes.SaveAsync(cancellationToken);
            return new Response(verified);
        }
    }
}
