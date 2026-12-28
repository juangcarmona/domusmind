using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class VerifyHomeCamera
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPost("/homes/{connectionId:guid}/camera/verify",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () => Results.Ok(await dispatcher.Dispatch(new Command(connectionId, body.EntityId, body.ExpectedRevision), ct))));

    internal sealed record Body(string? EntityId, long? ExpectedRevision);
    internal sealed record Command(Guid ConnectionId, string? EntityId, long? ExpectedRevision) : ICommand<Response>;
    internal sealed record Response(bool Verified);

    internal sealed class Handler(HomeOperatorChanges changes, HomeAssistantReadTransport transport) : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken ct)
        {
            if (!HomeAssistantReadTransport.IsCameraEntity(command.EntityId))
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, ct);
            if (!HomeCameraAccess.Reviewed(home.Operations.SingleOrDefault(x => x.Key == HomeCameraAccess.Operation)))
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);
            if (home.AssignedFamilyId is not { } household || !HomeCameraAccess.HasConsent(home, household))
                throw new OperationException(OperationCodes.DisclosureNotAcknowledged);
            if (!home.Enabled || !home.Entities.Any(x => x.EntityId == command.EntityId && HomeCameraAccess.SnapshotEligible(x)))
                throw new OperationException(OperationCodes.HomeEntityNotFound);

            // The verification request observes only whether a bounded image could be read. The operator receives no image.
            var verified = await transport.ReadSnapshotAsync(home.Id, command.EntityId!, ct) is not null;
            home.ObserveOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition, verified);
            await changes.SaveAsync(ct);
            return new Response(verified);
        }
    }
}
