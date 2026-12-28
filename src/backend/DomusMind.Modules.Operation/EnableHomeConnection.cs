using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>Enables or disables a connection while leaving operation review and verification independent.</summary>
internal static class EnableHomeConnection
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPut("/homes/{connectionId:guid}/enabled",
            (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(connectionId, body.Enabled, body.ExpectedRevision), ct);
                    return Results.NoContent();
                }));

    internal sealed record Body(bool? Enabled, long? ExpectedRevision);
    internal sealed record Command(Guid ConnectionId, bool? Enabled, long? ExpectedRevision) : ICommand<Done>;

    internal sealed class Handler(HomeOperatorChanges changes, HomeAssistantReadTransport transport) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            if (command.Enabled is not { } enabled)
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);
            var home = await changes.LoadAsync(command.ConnectionId, command.ExpectedRevision, cancellationToken);
            if (enabled && (!home.Configured || !transport.IsConfigured(home.Id)))
                throw new OperationException(OperationCodes.HomeConfigurationMissing);

            home.SetEnabled(enabled);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
