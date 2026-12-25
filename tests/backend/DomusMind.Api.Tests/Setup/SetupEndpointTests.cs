using System.Net.Http.Json;
using System.Net;
using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Modules.Setup;
using DomusMind.Modules.Setup.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Setup;

public sealed class SetupEndpointTests
{
    private sealed class FixedState : ISystemInitializationState
    {
        public Task<bool> IsInitializedAsync(CancellationToken cancellationToken) => Task.FromResult(false);
        public Task MarkInitializedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact]
    public async Task Anonymous_status_keeps_path_and_json_contract()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["Authentication:Mode"] = "oidc-bff";
        builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        builder.Services.AddSetupModule(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = "Host=localhost;Database=unused" }).Build());
        builder.Services.AddScoped<ISystemInitializationState, FixedState>();
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        builder.Services.AddDomusMindOpenApi();
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapSetupEndpoints();
        await app.StartAsync();
        var response = await app.GetTestClient().GetAsync("/api/setup/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("{\"isInitialized\":false}", await response.Content.ReadAsStringAsync());
        var denied = await app.GetTestClient().PostAsJsonAsync("/api/setup/initialize",
            new { email = "admin@example.invalid", password = "SyntheticPassword123!" });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var swagger = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        Assert.True(swagger.Paths.ContainsKey("/api/setup/status"));
        Assert.True(swagger.Paths.ContainsKey("/api/setup/initialize"));
        Assert.Contains(swagger.Paths["/api/setup/status"].Operations.Keys, x => x.ToString() == "Get");
        Assert.Contains(swagger.Paths["/api/setup/initialize"].Operations.Keys, x => x.ToString() == "Post");
        Assert.True(swagger.Paths["/api/setup/initialize"].Operations.Values.Single().Responses.ContainsKey("201"));
    }
}
