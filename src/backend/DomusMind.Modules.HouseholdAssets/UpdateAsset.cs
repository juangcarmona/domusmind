using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.HouseholdAssets;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.HouseholdAssets;

internal static class UpdateAsset
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/families/{familyId:guid}/assets/{id:guid}", async (Guid familyId, Guid id, AssetDetailsRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new UpdateAssetCommand(familyId, id, currentUser.UserId.Value, request), ct);
                return Results.Ok(result);
            }
            catch (AssetsException ex)
            {
                return AssetEndpointErrors.Result(ex);
            }
        }).Produces<AssetResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("HouseholdAssets");
    }

    internal sealed record UpdateAssetCommand(Guid FamilyId, Guid AssetId, Guid RequestedByUserId, AssetDetailsRequest Details) : ICommand<AssetResponse>;

internal sealed class UpdateAssetCommandHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization,
    IAssetReferenceReader references, IAssetMutationLock mutationLock, IEventLogWriter events) : ICommandHandler<UpdateAssetCommand, AssetResponse>
{
    public async Task<AssetResponse> Handle(UpdateAssetCommand command, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);
        await using var mutation = await mutationLock.BeginAsync(command.FamilyId, cancellationToken);
        await AssetAccess.Authorize(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);
        var asset = await AssetAccess.Find(db, command.FamilyId, command.AssetId, cancellationToken);
        AssetAccess.RequireRevision(asset, command.Details.ExpectedRevision);
        if (asset.IsArchived) throw new AssetsException(AssetsErrorCode.Conflict, "Archived assets are read-only.");
        await AssetAccess.ValidateReferences(db, references, command.FamilyId, asset.Id, command.Details, cancellationToken);
        AssetAccess.Apply(asset, command.Details);
        try
        {
            await events.WriteAsync([asset], cancellationToken);
            await mutation.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AssetsException(AssetsErrorCode.Conflict, "The asset changed. Reload it before editing.");
        }
        asset.ClearDomainEvents();
        return AssetAccess.Map(asset);
    }
}

}
