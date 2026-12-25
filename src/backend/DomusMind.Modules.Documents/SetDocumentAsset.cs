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

internal static class SetDocumentAsset
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/families/{familyId:guid}/documents/{documentId:guid}/asset",
                async (Guid familyId, Guid documentId, SetDocumentAssetRequest request, HttpContext http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    http.Response.Headers.CacheControl = "no-store,no-cache";
                    try
                    {
                        return Results.Ok(await commands.Dispatch(new Command(familyId, user.UserId!.Value, documentId,
                            request.ExpectedVersion, request.AssetId), ct));
                    }
                    catch (DocumentException error) { return Results.Json(new { code = error.Code }, statusCode: error.Status); }
                })
            .RequireAuthorization()
            .WithTags("Documents")
            .Produces<DocumentModel>(StatusCodes.Status200OK);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid DocumentId,
        long ExpectedVersion, Guid? AssetId) : ICommand<DocumentModel>;

    internal sealed class Handler(DocumentAccess access, IDocumentWriteLock writeLock, TimeProvider time, IAssetReader assets, DocumentWrites writes) : ICommandHandler<Command, DocumentModel>
    {
        public async Task<DocumentModel> Handle(Command command, CancellationToken ct)
        {
            var owner = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            await using var tx = await writeLock.BeginAsync(command.FamilyId, ct);
            await writeLock.FenceActorAsync(command.FamilyId, command.UserId, ct);
            await access.RequireMemberAsync(command.FamilyId, command.UserId, ct);
            var document = await writes.GetManagedAsync(command.FamilyId, owner, command.DocumentId, ct);
            if (document.AssetId == command.AssetId) return DocumentAccess.Map(document, owner, await access.IsManagerAsync(command.FamilyId, owner, ct));
            DocumentWrites.RequireVersion(document, command.ExpectedVersion);
            if (command.AssetId is { } assetId)
            {
                var active = await assets.IsActiveAsync(command.FamilyId, assetId, ct);
                if (!active) throw new DocumentException(404, "document_asset_not_available");
            }
            document.AssociateAsset(command.AssetId, time.GetUtcNow().UtcDateTime);
            return await writes.SaveAsync(document, owner, tx, ct);
        }
    }
}
