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

internal static class RevokeDocumentTelegramSearch
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete("/api/families/{familyId:guid}/documents/{documentId:guid}/telegram-search",
                async (Guid familyId, Guid documentId, HttpContext http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value, documentId), ct));
                    }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId) : ICommand<DocumentModel>;

    internal sealed class Handler(DocumentAccess access, IDocumentWriteLock writeLock, IDocumentStorage storage, TimeProvider time, DocumentWrites writes,
        DocumentRestrictions restrictions) : ICommandHandler<Command, DocumentModel>
    {
        public async Task<DocumentModel> Handle(Command command, CancellationToken ct)
        {
            var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var document = await writes.GetManagedAsync(command.FamilyId, owner, command.DocumentId, ct);
            // The removal ledger first (ADR-0027 decision 3), so an older restored volume cannot bring group search back.
            await restrictions.RecordSearchRevocationAsync(command.DocumentId, ct);
            storage.RecordAccessSnapshot(new(command.FamilyId, command.DocumentId, document.Version, 0,
                document.ShareWithWholeFamily, document.Grants.Select(grant => grant.MemberId.Value).ToArray(), false));
            if (!document.TelegramGroupSearchAllowed) return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
            document.RevokeTelegramGroupSearch(time.GetUtcNow().UtcDateTime);
            return await writes.SaveAsync(document, owner, tx, ct);
        }
    }
}
