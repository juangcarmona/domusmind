using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ReviewHomeCamera
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPut("/homes/{connectionId:guid}/camera/review",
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
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, ct);
            if (command.ObservedDefinitionHash != HomeCameraAccess.Definition)
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            var operation = home.Operations.SingleOrDefault(x => x.Key == HomeCameraAccess.Operation);
            if (operation?.ObservedDefinitionHash != HomeCameraAccess.Definition)
                home.ObserveOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition, verified: false);
            home.ReviewOperation(HomeCameraAccess.Operation, HomeCameraAccess.Definition);
            await changes.SaveAsync(ct);
            return Done.Instance;
        }
    }
}
