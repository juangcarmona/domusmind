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
using ConfirmBody = DomusMind.Modules.Operation.Contracts.ConfirmRepositoryApplication;

namespace DomusMind.Modules.Operation;

internal static class ConfirmRepositoryApplication
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapPost("/api/operator-agents/suricata/application/proposals/{id:guid}/confirm",
        async (Guid id, ConfirmBody body, ICommandDispatcher commands, CancellationToken ct) => await OperationHttp.Run(async () =>
        {
            var value = await commands.Dispatch(new Command(id, body.SpecificationDigest), ct);
            return Results.Accepted($"/api/operator-agents/suricata/application/requests/{value.Id}", value);
        }, OperationCodes.ApplicationChanged)).RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryApplicationAccepted>(StatusCodes.Status202Accepted).Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound).Produces(StatusCodes.Status409Conflict);
    internal sealed record Command(Guid Id, string ShownDigest) : ICommand<RepositoryApplicationAccepted>;
    internal sealed class Handler(ICurrentUser user, IRepositoryApplicationProfile profile, OperatorApplicationAccess access,
        ApplicationPreparationEvidence evidence, OperationDbContext db, RepositoryMutation mutations, IEventLogWriter events, TimeProvider clock)
        : ICommandHandler<Command, RepositoryApplicationAccepted>
    {
        public async Task<RepositoryApplicationAccepted> Handle(Command command, CancellationToken ct)
        {
            if (command.Id == Guid.Empty || !RepositoryWorkspaceRules.Hex(command.ShownDigest, 64)) throw new OperationException(OperationCodes.ApplicationChanged);
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current) throw new OperationException(OperationCodes.ApplicationForbidden);
            await using var mutation = await mutations.BeginAsync(command.Id, ct);
            var p = await db.RepositoryApplications.SingleOrDefaultAsync(p => p.Id == command.Id && p.OwnerAccountId == owner, ct)
                ?? throw new OperationException(OperationCodes.ApplicationNotFound);
            if (p.NodeId != current.NodeId || p.ProfileRevision != current.Revision || command.ShownDigest != p.SpecificationDigest
                || !await access.PermittedAsync(current.NodeId, ct)
                || await evidence.ReadAsync(p.PreparationId, owner, current.NodeId, ct) is not { } prepared
                || prepared.Preparation.ArtifactSha256 != p.ArtifactSha256) throw new OperationException(OperationCodes.ApplicationChanged);
            if (p.ConfirmedAt is not null) { await mutation.CommitAsync(ct); return new(p.Id, p.RootWorkId); }
            var enrollment = await access.EnrollmentAsync(current.NodeId, ct) ?? throw new OperationException(OperationCodes.ApplicationChanged);
            var capability = await db.Capabilities.AsNoTracking().Where(c => c.Id == RepositoryApplicationProtocol.Profile)
                .Select(c => c.DefinitionHash).SingleAsync(ct);
            var scope = ApplicationPreview.Scope(current, enrollment, prepared, capability, admission: true)
                ?? throw new OperationException(OperationCodes.ApplicationChanged);
            if (ApplicationPreview.Digest(p.Id, p.RootWorkId, owner, p.ExpiresAt, JsonSerializer.Serialize(scope, PreparationPreview.Json)) != p.SpecificationDigest)
                throw new OperationException(OperationCodes.ApplicationChanged);
            var outcome = p.Confirm(owner, current.NodeId, current.Revision, command.ShownDigest, clock.GetUtcNow());
            if (outcome == ApplicationConfirmation.Refused) throw new OperationException(OperationCodes.ApplicationChanged);
            if (outcome == ApplicationConfirmation.Confirmed) { await events.WriteAsync([p], ct); p.ClearDomainEvents(); }
            await mutation.CommitAsync(ct); return new(p.Id, p.RootWorkId);
        }
    }
}
