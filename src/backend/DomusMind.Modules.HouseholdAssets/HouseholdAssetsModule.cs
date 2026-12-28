using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.HouseholdAssets;

public static class HouseholdAssetsModule
{
    public static IServiceCollection AddHouseholdAssetsModule(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<RegisterAsset.RegisterAssetCommand, DomusMind.Contracts.HouseholdAssets.AssetResponse>, RegisterAsset.RegisterAssetCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateAsset.UpdateAssetCommand, DomusMind.Contracts.HouseholdAssets.AssetResponse>, UpdateAsset.UpdateAssetCommandHandler>();
        services.AddScoped<ICommandHandler<ArchiveAsset.ArchiveAssetCommand, DomusMind.Contracts.HouseholdAssets.AssetResponse>, ArchiveAsset.ArchiveAssetCommandHandler>();
        services.AddScoped<ICommandHandler<RestoreAsset.RestoreAssetCommand, DomusMind.Contracts.HouseholdAssets.AssetResponse>, RestoreAsset.RestoreAssetCommandHandler>();
        services.AddScoped<ICommandHandler<RegisterAssetLocation.RegisterAssetLocationCommand, DomusMind.Contracts.HouseholdAssets.AssetLocationResponse>, RegisterAssetLocation.RegisterAssetLocationCommandHandler>();
        services.AddScoped<IQueryHandler<GetAssetLocations.GetAssetLocationsQuery, IReadOnlyList<DomusMind.Contracts.HouseholdAssets.AssetLocationResponse>>, GetAssetLocations.GetAssetLocationsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAsset.GetAssetQuery, DomusMind.Contracts.HouseholdAssets.AssetResponse>, GetAsset.GetAssetQueryHandler>();
        services.AddScoped<IQueryHandler<GetAssets.GetAssetsQuery, IReadOnlyList<DomusMind.Contracts.HouseholdAssets.AssetResponse>>, GetAssets.GetAssetsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAssetCategories.Query, IReadOnlyList<string>>, GetAssetCategories.Handler>();
        return services;
    }

    public static IEndpointRouteBuilder MapHouseholdAssetsEndpoints(this IEndpointRouteBuilder routes)
    {
        GetAssetCategories.MapEndpoint(routes);
        GetAssets.MapEndpoint(routes);
        GetAsset.MapEndpoint(routes);
        GetAssetLocations.MapEndpoint(routes);
        RegisterAssetLocation.MapEndpoint(routes);
        RegisterAsset.MapEndpoint(routes);
        UpdateAsset.MapEndpoint(routes);
        ArchiveAsset.MapEndpoint(routes);
        RestoreAsset.MapEndpoint(routes);
        return routes;
    }
}
