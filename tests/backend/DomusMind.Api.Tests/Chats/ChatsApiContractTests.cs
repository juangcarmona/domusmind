using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Chats;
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

namespace DomusMind.Api.Tests.Chats;

/// <summary>Keeps private Notices and provider settings available after shared Chats are retired.</summary>
public sealed class ChatsApiContractTests
{
    private static readonly string[] ExpectedRoutes =
    [
        "GET:/api/chats",
        "GET:/api/chats/assistant/providers",
        "GET:/api/chats/{threadId:guid}/messages",
        "PUT:/api/chats/assistant/providers",
    ];

    [Fact]
    public async Task Only_notices_reads_and_provider_configuration_are_exposed()
    {
        using var host = await CreateHost();
        var routes = host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api/chats", StringComparison.Ordinal) == true)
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

        var replace = swagger.Paths["/api/chats/assistant/providers"].Operations[OperationType.Put];
        Assert.Equal("ReplaceAssistantProviderRouteRequest", replace.RequestBody.Content["application/json"].Schema.Reference.Id);
        Assert.Equal("AssistantProviderRouteResponse", replace.Responses["200"].Content["application/json"].Schema.Reference.Id);
        Assert.Contains("familyId", swagger.Paths["/api/chats"].Operations[OperationType.Get].Parameters.Select(p => p.Name));
        Assert.DoesNotContain(OperationType.Post, swagger.Paths["/api/chats"].Operations.Keys);
        Assert.DoesNotContain(OperationType.Post, swagger.Paths["/api/chats/{threadId}/messages"].Operations.Keys);
    }

    private static Task<IHost> CreateHost() => new HostBuilder().ConfigureWebHost(builder => builder.UseTestServer().ConfigureServices(services =>
    {
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddChatsHandlers();
        services.AddScoped<ICommandDispatcher, DomusMind.Infrastructure.Messaging.CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, DomusMind.Infrastructure.Messaging.QueryDispatcher>();
        services.AddScoped<ICurrentUser, DomusMind.Infrastructure.Auth.CurrentUserAccessor>();
        services.AddChatsPersistence(new ConfigurationBuilder().AddInMemoryCollection(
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
        app.UseEndpoints(endpoints => { endpoints.MapControllers(); endpoints.MapChatsEndpoints(); });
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
