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
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Modules.HouseholdAssets;

internal static class RegisterAssetLocation
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/families/{familyId:guid}/asset-locations", async (Guid familyId,
            CreateAssetLocationRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new RegisterAssetLocationCommand(familyId, currentUser.UserId.Value, request), ct);
                return Results.Created($"/api/families/{familyId:D}/asset-locations", result);
            }
            catch (AssetsException ex)
            {
                var status = ex.Code switch { AssetsErrorCode.AccessDenied => 403, AssetsErrorCode.InvalidInput => 400, _ => 500 };
                return Results.Json(new { error = ex.Message }, statusCode: status);
            }
        }).Produces<AssetLocationResponse>(StatusCodes.Status201Created).RequireAuthorization().WithTags("AssetLocations");
    }

    internal sealed record RegisterAssetLocationCommand(Guid FamilyId, Guid RequestedByUserId, CreateAssetLocationRequest Details) : ICommand<AssetLocationResponse>;

internal sealed class RegisterAssetLocationCommandHandler(HouseholdAssetsDbContext db, IFamilyAuthorizationService authorization,
    IAssetMutationLock mutationLock, IEventLogWriter events, IAssignedHomeReader? homes = null) : ICommandHandler<RegisterAssetLocationCommand, AssetLocationResponse>
{
    public async Task<AssetLocationResponse> Handle(RegisterAssetLocationCommand command, CancellationToken cancellationToken)
    {
        await AssetAccess.Authorize(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);
        await using var mutation = await mutationLock.BeginAsync(command.FamilyId, cancellationToken);
        if (command.Details.HomeId is { } homeId &&
            (homeId == Guid.Empty || homes is null || !await homes.IsAssignedAsync(command.FamilyId, homeId, cancellationToken)))
            throw new AssetsException(AssetsErrorCode.InvalidInput, "Choose a home assigned to this household.");
        AssetLocation location;
        try { location = AssetLocation.Create(AssetLocationId.New(), FamilyId.From(command.FamilyId), command.Details.Name, command.Details.Address, command.Details.HomeId); }
        catch (ArgumentException ex) { throw new AssetsException(AssetsErrorCode.InvalidInput, ex.Message); }
        db.Set<AssetLocation>().Add(location);
        await events.WriteAsync([location], cancellationToken);
        await mutation.CommitAsync(cancellationToken);
        location.ClearDomainEvents();
        return new(location.Id.Value, location.FamilyId.Value, location.Name, location.Address, location.HomeId);
    }
}

}
