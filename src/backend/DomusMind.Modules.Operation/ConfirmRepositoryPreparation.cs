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
using ConfirmBody = DomusMind.Modules.Operation.Contracts.ConfirmRepositoryPreparation;

namespace DomusMind.Modules.Operation;

internal static class ConfirmRepositoryPreparation
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/preparation/proposals/{id:guid}/confirm",
        async (Guid id, ConfirmBody body, ICommandDispatcher commands, CancellationToken ct) =>
            await OperationHttp.Run(async () =>
            {
                var value = await commands.Dispatch(new Command(id, body.SpecificationDigest), ct);
                return Results.Accepted($"/api/operator-agents/suricata/preparation/requests/{value.Id}", value);
            }, OperationCodes.PreparationChanged))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryPreparationAccepted>(StatusCodes.Status202Accepted).Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden).Produces(StatusCodes.Status404NotFound).Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id, string ShownDigest) : ICommand<RepositoryPreparationAccepted>;
    internal sealed class Handler(ICurrentUser user, IRepositoryOperatorProfile profile, OperatorRepositoryAccess access,
        OperationDbContext db, PreparationMutation mutations, IEventLogWriter events, TimeProvider clock)
        : ICommandHandler<Command, RepositoryPreparationAccepted>
    {
        public async Task<RepositoryPreparationAccepted> Handle(Command command, CancellationToken ct)
        {
            if (command.Id == Guid.Empty || !RepositoryWorkspaceRules.Hex(command.ShownDigest, 64))
                throw new OperationException(OperationCodes.PreparationChanged);
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current)
                throw new OperationException(OperationCodes.PreparationForbidden);
            await using var mutation = await mutations.BeginAsync(command.Id, ct);
            var preparation = await db.RepositoryPreparations.SingleOrDefaultAsync(p => p.Id == command.Id && p.OwnerAccountId == owner, ct);
            if (preparation is null) throw new OperationException(OperationCodes.PreparationNotFound);
            // Replay returns the existing identity; it never refreshes confirmation, authority, expiry or work.
            if (preparation.ConfirmedAt is not null)
            {
                if (preparation.NodeId != current.NodeId || preparation.ProfileRevision != current.Revision
                    || command.ShownDigest != preparation.SpecificationDigest || !await access.PermittedAsync(current.NodeId, ct))
                    throw new OperationException(OperationCodes.PreparationChanged);
                await mutation.CommitAsync(ct);
                return new(preparation.Id, preparation.RootWorkId);
            }
            if (preparation.NodeId != current.NodeId || preparation.ProfileRevision != current.Revision
                || await access.EnrollmentAsync(current.NodeId, ct) is not { } enrollment)
                throw new OperationException(OperationCodes.PreparationChanged);
            var original = PreparationPreview.View(preparation).Scope;
            var capabilityHash = await db.Capabilities.AsNoTracking().Where(c => c.Id == RepositoryPreparationProtocol.Profile)
                .Select(c => c.DefinitionHash).SingleAsync(ct);
            var nowJson = JsonSerializer.Serialize(PreparationPreview.Scope(current, enrollment, capabilityHash, original.Question), PreparationPreview.Json);
            if (PreparationPreview.Digest(preparation.Id, preparation.RootWorkId, owner, preparation.ExpiresAt, nowJson) != preparation.SpecificationDigest)
                throw new OperationException(OperationCodes.PreparationChanged);
            var outcome = preparation.Confirm(owner, current.NodeId, current.Revision, enrollment.Workspace.SourceSha256,
                command.ShownDigest, clock.GetUtcNow());
            if (outcome == PreparationConfirmation.Refused) throw new OperationException(OperationCodes.PreparationChanged);
            if (outcome == PreparationConfirmation.Confirmed)
            {
                await events.WriteAsync([preparation], ct);
                preparation.ClearDomainEvents();
            }
            await mutation.CommitAsync(ct);
            return new(preparation.Id, preparation.RootWorkId);
        }
    }
}
