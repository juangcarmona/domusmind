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

internal static class ProposeRepositoryPreparation
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/preparation/proposals",
        async (NewRepositoryPreparation body, ICommandDispatcher commands, CancellationToken ct) =>
            await OperationHttp.Run(async () => Results.Ok(await commands.Dispatch(new Command(body), ct)), OperationCodes.PreparationChanged))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryPreparationPreview>().Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(NewRepositoryPreparation Body) : ICommand<RepositoryPreparationPreview>;
    internal sealed class Handler(ICurrentUser user, IRepositoryOperatorProfile profile, OperatorRepositoryAccess access,
        OperationDbContext db, PreparationMutation mutations, IEventLogWriter events, TimeProvider clock)
        : ICommandHandler<Command, RepositoryPreparationPreview>
    {
        public async Task<RepositoryPreparationPreview> Handle(Command command, CancellationToken ct)
        {
            var b = command.Body;
            if (b.RequestId == Guid.Empty || b.Text?.Trim() is not { Length: > 0 and <= 4096 } question)
                throw new OperationException(OperationCodes.ArgumentNotAllowed);
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current || current.Revision != b.Revision)
                throw new OperationException(OperationCodes.PreparationForbidden);
            await using var mutation = await mutations.BeginAsync(b.RequestId, ct);
            if (await access.EnrollmentAsync(current.NodeId, ct) is not { } enrollment)
                throw new OperationException(OperationCodes.PreparationChanged);
            var capabilityHash = await db.Capabilities.AsNoTracking().Where(c => c.Id == RepositoryPreparationProtocol.Profile)
                .Select(c => c.DefinitionHash).SingleAsync(ct);
            var scope = PreparationPreview.Scope(current, enrollment, capabilityHash, question);
            var scopeJson = JsonSerializer.Serialize(scope, PreparationPreview.Json);
            if (scopeJson.Length > 32768) throw new OperationException(OperationCodes.ArgumentNotAllowed);
            var existing = await db.RepositoryPreparations.AsNoTracking().SingleOrDefaultAsync(p => p.Id == b.RequestId, ct);
            if (existing is not null)
            {
                if (existing.OwnerAccountId != owner || existing.PreviewJson != scopeJson)
                    throw new OperationException(OperationCodes.PreparationChanged);
                return PreparationPreview.View(existing);
            }
            var now = clock.GetUtcNow();
            var until = now.AddMinutes(5);
            var root = Guid.NewGuid();
            var digest = PreparationPreview.Digest(b.RequestId, root, owner, until, scopeJson);
            var preparation = new RepositoryPreparation(b.RequestId, root, owner, current.NodeId, current.Revision,
                enrollment.Workspace.SourceSha256, digest, scopeJson, now, until);
            db.RepositoryPreparations.Add(preparation);
            await events.WriteAsync([preparation], ct);
            preparation.ClearDomainEvents();
            await mutation.CommitAsync(ct);
            return PreparationPreview.View(preparation);
        }
    }
}
