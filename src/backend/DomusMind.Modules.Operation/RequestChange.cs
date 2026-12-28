using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Queues one action for a node. It needs a live, unused confirmation of this exact change (same node, action and arguments),
/// a usable grant and an enabled node. The confirmation is marked used in the same save, so it authorizes one request only
/// (BR-MACHINE-CHANGES). Agent group.
/// </summary>
internal static class RequestChange
{
    public static void MapAgentEndpoint(RouteGroupBuilder agentGroup) =>
        agentGroup.MapPost(
            "/nodes/{nodeId:guid}/changes",
            (Guid nodeId, ChangeRequestBody body, HttpContext context, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                OperationHttp.Run(async () =>
                {
                    var response = await dispatcher.Dispatch(
                        new Command(nodeId, body.CapabilityId, body.Arguments ?? [], body.ConfirmationId, OperatorAgentGateFilter.AgentName(context)),
                        cancellationToken);
                    return Results.Json(response, statusCode: StatusCodes.Status202Accepted);
                }));

    internal sealed record ChangeRequestBody(string CapabilityId, Dictionary<string, string>? Arguments, Guid ConfirmationId);

    internal sealed record Command(Guid NodeId, string CapabilityId, Dictionary<string, string> Arguments, Guid ConfirmationId, string RequestedBy)
        : ICommand<Response>;

    internal sealed record Response(Guid RequestId);

    internal sealed class Handler(OperationDbContext db, TimeProvider time, IOptions<OperationOptions> options) : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var prepared = await ChangeText.PrepareAsync(db, command.NodeId, command.CapabilityId, command.Arguments, cancellationToken);
            var confirmation = await db.Confirmations.SingleOrDefaultAsync(c => c.Id == command.ConfirmationId, cancellationToken)
                ?? throw new OperationException(OperationCodes.ConfirmationNotFound);
            if (confirmation.NodeId != prepared.Node.Id
                || confirmation.CapabilityId != prepared.Capability.Id
                || !string.Equals(confirmation.ChangeText, prepared.Text, StringComparison.Ordinal))
            {
                throw new OperationException(OperationCodes.ConfirmationDoesNotMatch);
            }

            var now = time.GetUtcNow();
            if (confirmation.UsedAt is not null)
            {
                throw new OperationException(OperationCodes.ConfirmationUsed);
            }

            if (now - confirmation.ConfirmedAt > options.Value.ConfirmationLifetime)
            {
                throw new OperationException(OperationCodes.ConfirmationNotLive);
            }

            confirmation.UsedAt = now;
            var request = new NodeWorkRequest
            {
                Id = Guid.NewGuid(),
                NodeId = prepared.Node.Id,
                CapabilityId = prepared.Capability.Id,
                ParametersJson = prepared.ParametersJson,
                RequestedBy = command.RequestedBy,
                ConfirmationId = confirmation.Id,
                IdempotencyKey = Guid.NewGuid().ToString("N"),
                State = RequestState.Queued,
                CreatedAt = now
            };
            db.Requests.Add(request);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new OperationException(OperationCodes.ConfirmationUsed);
            }

            return new Response(request.Id);
        }
    }
}
