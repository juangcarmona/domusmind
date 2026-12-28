using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents.Persistence;
using DomusMind.Modules.HouseholdAssets.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Modules.Documents.DocumentWriteInputs;

namespace DomusMind.Modules.Documents;

internal static class SetDocumentReaders
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/families/{familyId:guid}/documents/{documentId:guid}/readers",
                async (Guid familyId, Guid documentId, SetDocumentReadersRequest request, HttpContext http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value, documentId,
                            request.ExpectedVersion, request.MemberIds, request.ShareWithWholeFamily), ct));
                    }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId,
        long ExpectedVersion, IReadOnlyList<Guid> MemberIds, bool ShareWithWholeFamily = false) : ICommand<DocumentModel>;

    internal sealed class Handler(DocumentAccess access, IDocumentWriteLock writeLock, IDocumentStorage storage, TimeProvider time, DocumentWrites writes,
        DocumentRestrictions restrictions) : ICommandHandler<Command, DocumentModel>
    {
        public async Task<DocumentModel> Handle(Command command, CancellationToken ct)
        {
            var actor = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var document = await writes.GetManagedAsync(command.FamilyId, actor, command.DocumentId, ct);
            var readers = await access.ResolveReadersAsync(command.FamilyId, command.MemberIds, document.IsFamilyDocument ? null : document.OwnerId, ct);
            if (command.ShareWithWholeFamily && !document.IsFamilyDocument)
                throw new DocumentException(409, "document_private_scope");
            var unchanged = command.ShareWithWholeFamily == document.ShareWithWholeFamily
                && (command.ShareWithWholeFamily || readers.SetEquals(document.Grants.Select(x => x.MemberId)));
            var previous = storage.AccessSnapshots(command.FamilyId).SingleOrDefault(item => item.DocumentId == command.DocumentId);
            var expansion = command.ShareWithWholeFamily
                ? !document.ShareWithWholeFamily || previous is { WholeFamily: false }
                : readers.Any(member => !access.SnapshotAllows(document, member)
                    || !document.ShareWithWholeFamily && !document.Grants.Any(grant => grant.MemberId == member));
            if (!unchanged) DocumentWrites.RequireVersion(document, command.ExpectedVersion);

            // The removal ledger first (ADR-0027 decision 3): a restriction for every reader this change removes, a lift for every reader
            // it lists that the ledger denies. If the commit below fails, an extra restriction only keeps a member out.
            var everyone = access.ReadMembers(command.FamilyId).Select(member => member.Id).ToArray();
            var before = document.ShareWithWholeFamily ? everyone : document.Grants.Select(grant => grant.MemberId.Value).ToArray();
            var after = command.ShareWithWholeFamily ? everyone : readers.Select(member => member.Value).ToArray();
            await restrictions.RecordAudienceChangeAsync(command.DocumentId,
                before.Except(after).Where(member => member != document.OwnerId.Value).ToArray(), after, ct);
            if (!command.ShareWithWholeFamily)
            {
                var safeReaders = readers.Where(member => access.SnapshotAllows(document, member)
                    && (document.ShareWithWholeFamily || document.Grants.Any(grant => grant.MemberId == member)))
                    .Select(member => member.Value).ToArray();
                // Negative authority is durable first. A failed/uncommitted positive change cannot overwrite it.
                storage.RecordAccessSnapshot(new(command.FamilyId, command.DocumentId, document.Version, 0,
                    false, safeReaders, (previous?.AllowGroupSearch ?? true) && (document.IsFamilyDocument || document.TelegramGroupSearchAllowed)));
            }
            if (command.ShareWithWholeFamily) document.ShareWithFamily(time.GetUtcNow().UtcDateTime);
            else document.SetReaders(readers, time.GetUtcNow().UtcDateTime);
            var result = await writes.SaveAsync(document, actor, tx, ct);
            storage.RecordAccessSnapshot(new(command.FamilyId, command.DocumentId, document.Version,
                expansion ? document.Version : 0, document.ShareWithWholeFamily,
                document.Grants.Select(grant => grant.MemberId.Value).ToArray(),
                (previous?.AllowGroupSearch ?? true) && (document.IsFamilyDocument || document.TelegramGroupSearchAllowed)));
            return result;
        }
    }
}
