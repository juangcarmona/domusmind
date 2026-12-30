using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using IEventLogWriter = DomusMind.Application.Abstractions.Persistence.IEventLogWriter;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal static class ProposeRepositoryApplication
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/application/proposals",
        async (NewRepositoryApplication body, ICommandDispatcher commands, CancellationToken ct) =>
            await OperationHttp.Run(async () => Results.Ok(await commands.Dispatch(new Command(body), ct)), OperationCodes.ApplicationChanged))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryApplicationPreview>().Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status409Conflict);
    internal sealed record Command(NewRepositoryApplication Body) : ICommand<RepositoryApplicationPreview>;
    internal sealed class Handler(ICurrentUser user, IRepositoryApplicationProfile profile, OperatorApplicationAccess access,
        ApplicationPreparationEvidence evidence, OperationDbContext db, RepositoryMutation mutations, IEventLogWriter events, TimeProvider clock)
        : ICommandHandler<Command, RepositoryApplicationPreview>
    {
        public async Task<RepositoryApplicationPreview> Handle(Command command, CancellationToken ct)
        {
            var b = command.Body;
            if (b.RequestId == Guid.Empty || b.PreparationId == Guid.Empty || !RepositoryWorkspaceRules.Hex(b.ArtifactSha256, 64))
                throw new OperationException(OperationCodes.ArgumentNotAllowed);
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current || current.Revision != b.Revision)
                throw new OperationException(OperationCodes.ApplicationForbidden);
            await using var mutation = await mutations.BeginAsync(b.RequestId, ct);
            if (await evidence.ReadAsync(b.PreparationId, owner, current.NodeId, ct) is not { } prepared
                || prepared.Preparation.ArtifactSha256 != b.ArtifactSha256 || await access.EnrollmentAsync(current.NodeId, ct) is not { } enrollment)
                throw new OperationException(OperationCodes.ApplicationChanged);
            var capability = await db.Capabilities.AsNoTracking().Where(c => c.Id == RepositoryApplicationProtocol.Profile)
                .Select(c => c.DefinitionHash).SingleAsync(ct);
            var existing = await db.RepositoryApplications.AsNoTracking().SingleOrDefaultAsync(p => p.Id == b.RequestId, ct);
            if (existing is not null)
            {
                if (existing.OwnerAccountId != owner || existing.PreparationId != b.PreparationId || existing.ArtifactSha256 != b.ArtifactSha256
                    || existing.ProfileRevision != current.Revision || existing.NodeId != current.NodeId)
                    throw new OperationException(OperationCodes.ApplicationChanged);
                await mutation.CommitAsync(ct); return ApplicationPreview.View(existing);
            }
            var scope = ApplicationPreview.Scope(current, enrollment, prepared, capability, admission: true)
                ?? throw new OperationException(OperationCodes.ApplicationChanged);
            var json = JsonSerializer.Serialize(scope, PreparationPreview.Json);
            if (json.Length > 65536) throw new OperationException(OperationCodes.ArgumentNotAllowed);
            var now = clock.GetUtcNow(); var until = now.AddMinutes(5); var root = Guid.NewGuid();
            var p = new RepositoryApplication(b.RequestId, root, owner, current.NodeId, current.Revision, b.PreparationId,
                b.ArtifactSha256, ApplicationPreview.Digest(b.RequestId, root, owner, until, json), json, now, until);
            db.RepositoryApplications.Add(p); await events.WriteAsync([p], ct); p.ClearDomainEvents();
            await mutation.CommitAsync(ct); return ApplicationPreview.View(p);
        }
    }
}
