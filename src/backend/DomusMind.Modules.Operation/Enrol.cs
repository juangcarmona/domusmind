using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Binds the calling certificate's fingerprint to the node the token was created for. A token works once and before it
/// expires; unknown, used, expired and wrong-name tokens give the same refusal. A second token rebinds a renewed certificate.
/// </summary>
internal static class Enrol
{
    public static void MapEndpoint(RouteGroupBuilder nodeGroup) =>
        nodeGroup.MapPost(NodeRoutes.Enrol, async (HttpContext context, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
        {
            var body = await OperationHttp.ReadNodeBody(context.Request, NodeProtocolJson.Default.NodeEnrolment, cancellationToken);
            if (body is null || string.IsNullOrWhiteSpace(body.Token) || string.IsNullOrWhiteSpace(body.NodeName))
            {
                return Results.BadRequest();
            }

            return await OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(body.Token, body.NodeName, OperationHttp.Fingerprint(context)), cancellationToken);
                return Results.Ok();
            });
        });

    internal sealed record Command(string Token, string NodeName, string CertificateFingerprint) : ICommand<Response>;

    internal sealed record Response(Guid NodeId);

    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Response>
    {
        public async Task<Response> Handle(Command command, CancellationToken cancellationToken)
        {
            var now = time.GetUtcNow();
            var hash = OperationHash.Sha256(command.Token);
            var token = await db.EnrolmentTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
            if (token is null || token.UsedAt is not null || token.ExpiresAt <= now)
            {
                throw new OperationException(OperationCodes.EnrolmentTokenInvalid);
            }

            var node = await db.Nodes.SingleAsync(n => n.Id == token.NodeId, cancellationToken);
            if (!string.Equals(node.Name, command.NodeName, StringComparison.Ordinal))
            {
                throw new OperationException(OperationCodes.EnrolmentTokenInvalid);
            }

            if (node.State == NodeState.Disabled)
            {
                throw new OperationException(OperationCodes.NodeDisabled);
            }

            if (await db.Nodes.AnyAsync(n => n.Id != node.Id && n.CertificateFingerprint == command.CertificateFingerprint, cancellationToken))
            {
                throw new OperationException(OperationCodes.CertificateBoundToAnotherNode);
            }

            token.UsedAt = now;
            node.CertificateFingerprint = command.CertificateFingerprint;
            node.State = NodeState.Enabled;
            node.EnrolledAt ??= now;
            node.LastSeenAt = now;
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new OperationException(OperationCodes.EnrolmentTokenInvalid);
            }

            return new Response(node.Id);
        }
    }
}
