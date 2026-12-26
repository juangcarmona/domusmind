using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Modules.Operation;

/// <summary>Registers a private deployment mapping without enabling, reviewing or verifying it (BR-CONFIGURED-IS-NOT-AUTHORIZED).</summary>
internal static class RegisterHomeConnection
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapPost("/homes", (Body body, ICommandDispatcher dispatcher, CancellationToken ct) =>
            OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(body.ConnectionId, body.HomeId, body.Name), ct);
                return Results.Created("/api/operation/homes", new { id = body.ConnectionId });
            }));

    internal sealed record Body(Guid ConnectionId, Guid HomeId, string? Name);
    internal sealed record Command(Guid ConnectionId, Guid HomeId, string? Name) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db, HomeAssistantReadTransport transport) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var name = command.Name?.Trim();
            if (command.ConnectionId == Guid.Empty || command.HomeId == Guid.Empty || string.IsNullOrEmpty(name) || name.Length > ReadHome.MaxRoomAndHomeLength)
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);
            if (!transport.IsConfigured(command.ConnectionId))
                throw new OperationException(OperationCodes.HomeConfigurationMissing);
            if (await db.HomeAssistantConnections.AnyAsync(x => x.Id == command.ConnectionId, cancellationToken))
                throw new OperationException(OperationCodes.HomeConnectionAlreadyRegistered);

            var connection = HomeAssistantConnection.Create(command.ConnectionId, command.HomeId, name);
            connection.SetConfigured(true);
            connection.ObserveOperation(HomeOperatorChanges.ReadState, HomeOperatorChanges.ReadStateDefinition, verified: false);
            db.HomeAssistantConnections.Add(connection);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                throw new OperationException(OperationCodes.HomeConnectionAlreadyRegistered);
            }
            return Done.Instance;
        }
    }
}
