using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Queues a reading for a node. It is queued only when the capability is a reading, the node is enabled and the grant is
/// usable; otherwise nothing is queued and the node is never contacted (FR-NODE-OBSERVATIONS). Who may call this is decided
/// at the endpoint (the operator's own agents); the handler records who asked.
/// </summary>
internal static class RequestReading
{
    internal sealed record Command(Guid NodeId, string CapabilityId, Dictionary<string, string> Arguments, string RequestedBy) : ICommand<Response>;

    internal sealed record Response(Guid RequestId);

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var capability = await GrantCheck.CapabilityAsync(db, command.CapabilityId, cancellationToken);
            if (capability.Kind != CapabilityKind.Reading)
            {
                throw new OperationException(OperationCodes.NotAReading);
            }

            var node = await GrantCheck.EnabledNodeAsync(db, command.NodeId, cancellationToken);
            if (!await GrantCheck.IsUsableAsync(db, node.Id, capability, cancellationToken))
            {
                throw new OperationException(OperationCodes.GrantNotUsable);
            }

            GrantCheck.EnsureArguments(capability.Id, command.Arguments);
            var request = new NodeWorkRequest
            {
                Id = Guid.NewGuid(),
                NodeId = node.Id,
                CapabilityId = capability.Id,
                ParametersJson = JsonSerializer.Serialize(command.Arguments.OrderBy(a => a.Key, StringComparer.Ordinal).ToDictionary()),
                RequestedBy = command.RequestedBy,
                IdempotencyKey = Guid.NewGuid().ToString("N"),
                State = RequestState.Queued,
                CreatedAt = time.GetUtcNow()
            };
            db.Requests.Add(request);
            await db.SaveChangesAsync(cancellationToken);
            return new Response(request.Id);
        }
    }
}
