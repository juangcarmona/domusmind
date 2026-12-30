using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>One enrolled node reports readiness. This updates its registry record and grants nothing.</summary>
internal static class ReportExecutionAvailability
{
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost(NodeExecutionProtocol.AvailabilityPath,
        async (HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, NodeExecutionJson.Default.NodeExecutionAvailability, ct, 2048);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                await commands.Dispatch(new Command(OperationHttp.NodeId(http), body), ct);
                return Results.NoContent();
            });
        });

    internal sealed record Command(Guid NodeId, NodeExecutionAvailability Body) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var body = command.Body;
            if (!Code(body.Profile) || !Code(body.EngineVersion) || !Digest(body.EngineSha256) || !Digest(body.PolicyHash))
                throw new OperationException(OperationCodes.ArgumentNotAllowed);
            var node = await GrantCheck.EnabledNodeAsync(db, command.NodeId, ct);
            node.ExecutionProfile = body.Profile;
            node.ExecutionEngineVersion = body.EngineVersion;
            node.ExecutionEngineSha256 = body.EngineSha256;
            node.ExecutionPolicyHash = body.PolicyHash;
            node.ExecutionSeenAt = time.GetUtcNow();
            node.LastSeenAt = node.ExecutionSeenAt;
            node.ExecutionReady = body.Ready && NodeExecutionProtocol.Supports(new(body.ProtocolVersion, body.Profile, body.EngineVersion))
                && body.EngineSha256 == NodeExecutionProtocol.EngineSha256 && body.PolicyHash.Length == 64;
            await db.SaveChangesAsync(ct);
            return Done.Instance;
        }

        private static bool Code(string? value) => value is { Length: > 0 and <= 64 }
            && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
        private static bool Digest(string? value) => value is not null && (value.Length == 0
            || value.Length == 64 && value.All(char.IsAsciiHexDigit));
    }
}
