using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>One enrolled node advertises its curated source identity. Availability grants no write permission.</summary>
internal static class ReportRepositoryAvailability
{
    public const string Path = "/node/preparation/v1/availability";
    public static void MapEndpoint(RouteGroupBuilder nodes) => nodes.MapPost(Path,
        async (HttpContext http, ICommandDispatcher commands, CancellationToken ct) =>
        {
            var body = await OperationHttp.ReadNodeBody(http.Request, RepositoryPreparationJson.Default.RepositoryWorkspaceAvailability, ct, 16384);
            return body is null ? Results.BadRequest() : await OperationHttp.Run(async () =>
            {
                await commands.Dispatch(new Command(OperationHttp.NodeId(http), body), ct);
                return Results.NoContent();
            });
        });

    internal sealed record Command(Guid NodeId, RepositoryWorkspaceAvailability Body) : ICommand<Done>;
    internal sealed class Handler(OperationDbContext db, TimeProvider clock) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            var b = command.Body;
            if (b.ProtocolVersion != RepositoryPreparationProtocol.Version || b.Profile != RepositoryPreparationProtocol.Profile
                || b.EngineVersion != NodeExecutionProtocol.EngineVersion || b.EngineSha256 != NodeExecutionProtocol.EngineSha256
                || b.Ready && (!RepositoryWorkspaceRules.Hex(b.RuntimeSha256, 64) || !RepositoryWorkspaceRules.Hex(b.PolicyHash, 64) || !RepositoryWorkspaceRules.Valid(b.Workspace))
                || !b.Ready && b.RuntimeSha256 != "" && !RepositoryWorkspaceRules.Hex(b.RuntimeSha256, 64)
                || !b.Ready && b.PolicyHash != "" && !RepositoryWorkspaceRules.Hex(b.PolicyHash, 64)
                || b.Workspace is not null && !RepositoryWorkspaceRules.Valid(b.Workspace))
                throw new OperationException(OperationCodes.ArgumentNotAllowed);
            var node = await GrantCheck.EnabledNodeAsync(db, command.NodeId, ct);
            node.RepositoryReady = b.Ready;
            node.RepositoryWorkspaceJson = b.Workspace is null ? null : JsonSerializer.Serialize(b.Workspace,
                RepositoryPreparationJson.Default.RepositoryWorkspaceMetadata);
            node.RepositoryPolicyHash = b.PolicyHash.Length == 64 ? b.PolicyHash : null;
            node.RepositoryRuntimeHash = b.RuntimeSha256.Length == 64 ? b.RuntimeSha256 : null;
            node.RepositorySeenAt = clock.GetUtcNow();
            node.LastSeenAt = node.RepositorySeenAt;
            await db.SaveChangesAsync(ct);
            return Done.Instance;
        }
    }
}
