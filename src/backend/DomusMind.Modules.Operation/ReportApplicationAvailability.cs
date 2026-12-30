using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class ReportApplicationAvailability
{
    public const string Path = "/node/application/v1/availability";
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost(Path,
        async (HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, RepositoryApplicationJson.Default.RepositoryApplicationAvailability, ct, 4096);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                await commands.Dispatch(new Command(OperationHttp.NodeId(http), body), ct); return Results.NoContent();
            });
        });
    internal sealed record Command(Guid NodeId, RepositoryApplicationAvailability Body) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, TimeProvider clock) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var b = command.Body;
            if (b.ProtocolVersion != 1 || b.Profile != RepositoryApplicationProtocol.Profile
                || b.Ready && (!RepositoryWorkspaceRules.Hex(b.PolicyHash, 64) || !RepositoryApplicationRules.Target(b.Target))
                || !b.Ready && b.PolicyHash != "" && !RepositoryWorkspaceRules.Hex(b.PolicyHash, 64)
                || b.Target is not null && !RepositoryApplicationRules.Target(b.Target)) throw new OperationException(OperationCodes.ArgumentNotAllowed);
            var node = await GrantCheck.EnabledNodeAsync(db, command.NodeId, ct);
            node.ApplicationReady = b.Ready; node.ApplicationPolicyHash = b.PolicyHash.Length == 64 ? b.PolicyHash : null;
            // A transport/runtime outage is not a new enrollment. Preserve identity for already confirmed work.
            if (b.Target is not null) node.ApplicationTargetJson = JsonSerializer.Serialize(b.Target, RepositoryApplicationJson.Default.RepositoryApplicationTarget);
            node.ApplicationSeenAt = clock.GetUtcNow(); node.LastSeenAt = node.ApplicationSeenAt;
            await db.SaveChangesAsync(ct); return Done.Instance;
        }
    }
}
