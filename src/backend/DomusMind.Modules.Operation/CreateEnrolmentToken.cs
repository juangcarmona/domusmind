using System.Security.Cryptography;
using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>Creates a one-time enrolment token for a node. The token is returned once and stored only as a hash.</summary>
internal static class CreateEnrolmentToken
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPost("/nodes/{nodeId:guid}/enrolment-tokens", (Guid nodeId, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () => Results.Ok(await dispatcher.Dispatch(new Command(nodeId), cancellationToken))));

    internal sealed record Command(Guid NodeId) : ICommand<Response>;

    internal sealed record Response(string Token, DateTimeOffset ExpiresAt);

    internal sealed class Handler(OperationDbContext db, TimeProvider time, IOptions<OperationOptions> options)
        : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var node = await db.Nodes.SingleOrDefaultAsync(n => n.Id == command.NodeId, cancellationToken)
                ?? throw new OperationException(OperationCodes.NodeNotFound);
            if (node.State == NodeState.Disabled)
            {
                throw new OperationException(OperationCodes.NodeDisabled);
            }

            var token = Base64Url(RandomNumberGenerator.GetBytes(32));
            var expiresAt = time.GetUtcNow() + options.Value.EnrolmentTokenLifetime;
            db.EnrolmentTokens.Add(new EnrolmentToken
            {
                Id = Guid.NewGuid(),
                NodeId = node.Id,
                TokenHash = OperationHash.Sha256(token),
                ExpiresAt = expiresAt
            });
            await db.SaveChangesAsync(cancellationToken);
            return new Response(token, expiresAt);
        }

        private static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
