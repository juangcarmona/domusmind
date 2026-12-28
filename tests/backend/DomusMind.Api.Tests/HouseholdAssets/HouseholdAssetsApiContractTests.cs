using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.HouseholdAssets;

public sealed partial class HouseholdAssetsApiTests
{
    [Fact]
    public async Task EndpointRoutesKeepTheirVerbsPathsAndAuthorization()
    {
        using var host = await CreateHost();
        var routes = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.Contains("/assets", StringComparison.Ordinal) == true
                || endpoint.RoutePattern.RawText?.Contains("/asset-locations", StringComparison.Ordinal) == true)
            .ToArray();
        var actual = routes.SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
            .Select(method => $"{method}:{endpoint.RoutePattern.RawText}")).OrderBy(value => value).ToArray();
        var expected = new[]
        {
            "DELETE:/api/families/{familyId:guid}/assets/{id:guid}",
            "GET:/api/families/{familyId:guid}/asset-locations",
            "GET:/api/families/{familyId:guid}/assets",
            "GET:/api/families/{familyId:guid}/assets/categories",
            "GET:/api/families/{familyId:guid}/assets/{id:guid}",
            "POST:/api/families/{familyId:guid}/asset-locations",
            "POST:/api/families/{familyId:guid}/assets",
            "POST:/api/families/{familyId:guid}/assets/{id:guid}/archive",
            "POST:/api/families/{familyId:guid}/assets/{id:guid}/restore",
            "PUT:/api/families/{familyId:guid}/assets/{id:guid}"
        };
        Assert.Equal(expected.OrderBy(value => value), actual);
        Assert.All(routes, endpoint => Assert.NotNull(endpoint.Metadata.GetMetadata<IAuthorizeData>()));
    }

    [Fact]
    public async Task OpenApiKeepsAssetRequestAndResponseModels()
    {
        using var host = await CreateHost();
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        var create = swagger.Paths["/api/families/{familyId}/assets"].Operations
            [Microsoft.OpenApi.Models.OperationType.Post];
        Assert.Equal("AssetDetailsRequest", create.RequestBody.Content["application/json"].Schema.Reference.Id);
        Assert.Equal("AssetResponse", create.Responses["201"].Content["application/json"].Schema.Reference.Id);
        Assert.Contains("name", swagger.Components.Schemas["AssetDetailsRequest"].Properties.Keys);
        Assert.Contains("revision", swagger.Components.Schemas["AssetResponse"].Properties.Keys);
    }

}
