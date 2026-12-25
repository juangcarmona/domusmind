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

internal static class ArchiveAsset
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapDelete("/api/families/{familyId:guid}/assets/{id:guid}", async (Guid familyId, Guid id, long? expectedRevision,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new ArchiveAssetCommand(familyId, id, currentUser.UserId.Value) { ExpectedRevision = expectedRevision }, ct);
                return Results.Ok(result);
            }
            catch (AssetsException ex)
            {
                return AssetEndpointErrors.Result(ex);
            }
        }).Produces<AssetResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("HouseholdAssets");
        routes.MapPost("/api/families/{familyId:guid}/assets/{id:guid}/archive", async (Guid familyId, Guid id,
            long? expectedRevision, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new ArchiveAssetCommand(familyId, id, currentUser.UserId.Value)
                    { ExpectedRevision = expectedRevision }, ct);
                return Results.Ok(result);
            }
            catch (AssetsException ex)
            {
                return AssetEndpointErrors.Result(ex);
            }
        }).Produces<AssetResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("HouseholdAssets");
    }

    internal sealed record ArchiveAssetCommand(Guid FamilyId, Guid AssetId, Guid RequestedByUserId) : ICommand<AssetResponse>
{
    public long? ExpectedRevision { get; init; }
}

internal sealed class ArchiveAssetCommandHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization,
    IAssetMutationLock mutationLock, IEventLogWriter events) : ICommandHandler<ArchiveAssetCommand, AssetResponse>
{
    public async Task<AssetResponse> Handle(ArchiveAssetCommand command, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);
        await using var mutation = await mutationLock.BeginAsync(command.FamilyId, cancellationToken);
        await AssetAccess.Authorize(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);
        var asset = await AssetAccess.Find(db, command.FamilyId, command.AssetId, cancellationToken);
        AssetAccess.RequireRevision(asset, command.ExpectedRevision);
        if (asset.IsArchived) throw new AssetsException(AssetsErrorCode.Conflict, "Asset is already archived.");
        asset.Archive();
        try
        {
            await events.WriteAsync([asset], cancellationToken);
            await mutation.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AssetsException(AssetsErrorCode.Conflict, "The asset changed. Reload it before changing its lifecycle.");
        }
        asset.ClearDomainEvents();
        return AssetAccess.Map(asset);
    }
}

}
