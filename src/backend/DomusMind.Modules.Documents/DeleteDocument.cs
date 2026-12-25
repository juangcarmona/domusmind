using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Documents;

internal static class DeleteDocument
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete("/api/families/{familyId:guid}/documents/{documentId:guid}",
                async (Guid familyId, Guid documentId, long expectedVersion, HttpContext http,
                    ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value,
                            documentId, expectedVersion), ct));
                    }
                    catch (DocumentException error)
                    {
                        return Results.Json(new { code = error.Code }, statusCode: error.Status);
                    }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentDeletionModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId, long ExpectedVersion)
        : ICommand<DocumentDeletionModel>;

    internal sealed class Handler(IDomusMindDbContext db, DocumentAccess access, IDocumentWriteLock writeLock,
        IDocumentStorage storage, IEventLogWriter events, TimeProvider time)
        : ICommandHandler<Command, DocumentDeletionModel>
    {
        public async Task<DocumentDeletionModel> Handle(Command command, CancellationToken ct)
        {
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            await using var mutation = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            var actor = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var id = new DocumentId(command.DocumentId);
            // Include tombstones only for an authorized retry; never resurrect a creation request.
            var document = await db.Set<HouseholdDocument>().SingleOrDefaultAsync(x => x.Id == id
                && x.FamilyId == new FamilyId(command.FamilyId), ct) ?? throw new DocumentException(404, "document_not_found");
            var allowed = document.IsFamilyDocument
                ? await access.IsManagerAsync(command.FamilyId, actor, ct) : document.OwnerId == actor;
            if (!allowed) throw new DocumentException(404, "document_not_found");
            var retained = storage.Deletions().SingleOrDefault(item => item.FamilyId == command.FamilyId && item.DocumentId == command.DocumentId);
            if (document.DeletedAtUtc is not null || retained is not null)
                return new(true, retained?.WithdrawalCompleted != true);
            if (document.Version != command.ExpectedVersion) throw new DocumentException(409, "document_changed");
            var index = await db.Set<DocumentContentIndex>().AsNoTracking().SingleOrDefaultAsync(x => x.DocumentId == id, ct);
            var revisions = new[] { index?.SourceRevision, index?.ActiveSourceRevision }
                .OfType<string>().Where(value => value.Length > 0).Distinct().ToArray();
            var now = time.GetUtcNow().UtcDateTime;
            // This independently durable intent is the point of no return. An older DB restore must respect it.
            storage.RecordDeletion(new(command.FamilyId, command.DocumentId,
                document.Revisions.Select(file => file.Id).ToArray(), revisions, now));
            document.Delete(now);
            await db.Set<DocumentSynopsis>().Where(s => s.DocumentId == id && s.FamilyId == command.FamilyId).ExecuteDeleteAsync(ct);
            await events.WriteAsync([document], ct);
            await mutation.CommitAsync(ct);
            document.ClearDomainEvents();
            return new(true, true);
        }
    }
}
