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

internal static class RegisterAsset
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/families/{familyId:guid}/assets", async (Guid familyId, AssetDetailsRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new RegisterAssetCommand(familyId, currentUser.UserId.Value, request), ct);
                return Results.Created($"/api/families/{familyId:D}/assets/{result.Id:D}", result);
            }
            catch (AssetsException ex)
            {
                return AssetEndpointErrors.Result(ex);
            }
        }).Produces<AssetResponse>(StatusCodes.Status201Created).RequireAuthorization().WithTags("HouseholdAssets");
    }

    internal sealed record RegisterAssetCommand(Guid FamilyId, Guid RequestedByUserId, AssetDetailsRequest Details) : ICommand<AssetResponse>;

internal sealed class RegisterAssetCommandHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization,
    IAssetReferenceReader references, IAssetMutationLock mutationLock, IEventLogWriter events) : ICommandHandler<RegisterAssetCommand, AssetResponse>
{
    public async Task<AssetResponse> Handle(RegisterAssetCommand command, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);
        await using var mutation = await mutationLock.BeginAsync(command.FamilyId, cancellationToken);
        Asset asset;
        try
        {
            asset = Asset.Create(AssetId.New(), FamilyId.From(command.FamilyId), command.Details.Name, command.Details.Category);
        }
        catch (ArgumentException ex) { throw new AssetsException(AssetsErrorCode.InvalidInput, ex.Message); }
        await AssetAccess.ValidateReferences(db, references, command.FamilyId, asset.Id, command.Details, cancellationToken);
        AssetAccess.Apply(asset, command.Details);
        db.Set<Asset>().Add(asset);
        await events.WriteAsync([asset], cancellationToken);
        await mutation.CommitAsync(cancellationToken);
        asset.ClearDomainEvents();
        return AssetAccess.Map(asset);
    }
}

}
