using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Responsibilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Responsibilities;

/// <summary>Pins the HTTP surface that the Responsibilities move must keep unchanged.</summary>
public sealed class ResponsibilitiesApiContractTests
{
    private static readonly string[] ExpectedRoutes =
    [
        "DELETE:/api/responsibility-domains/{id:guid}/secondary-owners/{memberId:guid}",
        "GET:/api/responsibility-domains",
        "GET:/api/responsibility-domains/balance",
        "GET:/api/responsibility-domains/overload",
        "GET:/api/responsibility-domains/visibility",
        "GET:/api/responsibility-domains/{id:guid}/suggest-owner",
        "PATCH:/api/responsibility-domains/{id:guid}/color",
        "PATCH:/api/responsibility-domains/{id:guid}/rename",
        "POST:/api/responsibility-domains",
        "POST:/api/responsibility-domains/{id:guid}/archive",
        "POST:/api/responsibility-domains/{id:guid}/primary-owner",
        "POST:/api/responsibility-domains/{id:guid}/restore",
        "POST:/api/responsibility-domains/{id:guid}/secondary-owners",
        "POST:/api/responsibility-domains/{id:guid}/transfer",
    ];

    [Fact]
    public async Task The_operations_keep_their_verbs_paths_and_authorization()
    {
        using var host = await CreateHost();
        var routes = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api/responsibility-domains", StringComparison.Ordinal) == true)
            .ToArray();
        var actual = routes.SelectMany(endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods
            .Select(method => $"{method}:{endpoint.RoutePattern.RawText}")).OrderBy(value => value, StringComparer.Ordinal).ToArray();

        Assert.Equal(ExpectedRoutes.OrderBy(value => value, StringComparer.Ordinal), actual);
        Assert.All(routes, endpoint => Assert.NotNull(endpoint.Metadata.GetMetadata<IAuthorizeData>()));
    }

    [Fact]
    public async Task OpenApi_keeps_the_request_and_response_models()
    {
        using var host = await CreateHost();
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var create = swagger.Paths["/api/responsibility-domains"].Operations[OperationType.Post];
        Assert.Equal("CreateResponsibilityDomainRequest", create.RequestBody.Content["application/json"].Schema.Reference.Id);
        Assert.Equal("CreateResponsibilityDomainResponse", create.Responses["201"].Content["application/json"].Schema.Reference.Id);
        var list = swagger.Paths["/api/responsibility-domains"].Operations[OperationType.Get];
        Assert.Equal("HouseholdAreasResponse", list.Responses["200"].Content["application/json"].Schema.Reference.Id);
        var balance = swagger.Paths["/api/responsibility-domains/balance"].Operations[OperationType.Get];
        Assert.Equal("ResponsibilityBalanceResponse", balance.Responses["200"].Content["application/json"].Schema.Reference.Id);
        Assert.Contains("name", swagger.Components.Schemas["CreateResponsibilityDomainRequest"].Properties.Keys);
        Assert.Contains("familyId", swagger.Components.Schemas["CreateResponsibilityDomainRequest"].Properties.Keys);
    }

    private static Task<IHost> CreateHost() => new HostBuilder().ConfigureWebHost(builder => builder.UseTestServer().ConfigureServices(services =>
    {
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddResponsibilitiesHandlers();
        services.AddScoped<ICommandDispatcher, DomusMind.Infrastructure.Messaging.CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, DomusMind.Infrastructure.Messaging.QueryDispatcher>();
        services.AddScoped<ICurrentUser, DomusMind.Infrastructure.Auth.CurrentUserAccessor>();
        services.AddResponsibilitiesPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = "Host=localhost;Database=contract_only" }).Build());
        services.AddAuthentication("Contract").AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions,
            ContractAuthenticationHandler>("Contract", _ => { });
        services.AddAuthorization();
        services.AddDomusMindOpenApi();
        services.AddControllers().AddApplicationPart(typeof(DomusMind.Api.Controllers.SystemController).Assembly);
    }).Configure(app =>
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints => { endpoints.MapControllers(); endpoints.MapResponsibilitiesEndpoints(); });
    })).StartAsync();

    private sealed class ContractAuthenticationHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger, System.Text.Encodings.Web.UrlEncoder encoder)
        : Microsoft.AspNetCore.Authentication.AuthenticationHandler<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<Microsoft.AspNetCore.Authentication.AuthenticateResult> HandleAuthenticateAsync()
            => Task.FromResult(Microsoft.AspNetCore.Authentication.AuthenticateResult.NoResult());
    }
}
