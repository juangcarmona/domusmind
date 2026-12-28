using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>
/// The operator confirms one exact change (BR-MACHINE-CHANGES). The command carries the text the operator saw; it is recorded
/// only when it equals the text built now from the node, the catalogue entry and the arguments. Operator group only: the
/// agent group has no route that confirms.
/// </summary>
internal static class ConfirmChange
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost(
            "/nodes/{nodeId:guid}/changes/confirmations",
            (Guid nodeId, ConfirmBody body, System.Security.Claims.ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                OperationHttp.Run(async () =>
                {
                    var response = await dispatcher.Dispatch(
                        new Command(nodeId, body.CapabilityId, body.Arguments ?? [], body.ChangeText, OperationHttp.Reviewer(user)), cancellationToken);
                    return Results.Json(response, statusCode: StatusCodes.Status201Created);
                }));

    internal sealed record ConfirmBody(string CapabilityId, Dictionary<string, string>? Arguments, string ChangeText);

    internal sealed record Command(Guid NodeId, string CapabilityId, Dictionary<string, string> Arguments, string ChangeText, string ConfirmedBy)
        : ICommand<Response>;

    internal sealed record Response(Guid ConfirmationId);

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var prepared = await ChangeText.PrepareAsync(db, command.NodeId, command.CapabilityId, command.Arguments, cancellationToken);
            if (!string.Equals(prepared.Text, command.ChangeText, StringComparison.Ordinal))
            {
                throw new OperationException(OperationCodes.ConfirmationDoesNotMatch);
            }

            var confirmation = new ChangeConfirmation
            {
                Id = Guid.NewGuid(),
                NodeId = prepared.Node.Id,
                CapabilityId = prepared.Capability.Id,
                ChangeText = prepared.Text,
                ConfirmedBy = command.ConfirmedBy,
                ConfirmedAt = time.GetUtcNow()
            };
            db.Confirmations.Add(confirmation);
            await db.SaveChangesAsync(cancellationToken);
            return new Response(confirmation.Id);
        }
    }
}
