using System.Net;
using System.Text.Json;
using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Modules.Languages;
using DomusMind.Modules.Languages.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Languages;

/// <summary>
/// ADR-0023 and ADR-0026: the Languages module serves the unchanged public contract through one Minimal API endpoint.
/// The host here is the module composition plus the real dispatcher and OpenAPI wiring, with an in-memory reader.
/// </summary>
public sealed class LanguagesEndpointTests
{
    private sealed class FixedReader : ISupportedLanguageReader
    {
        private static readonly SupportedLanguageItem[] Items =
        [
            new("en", "en-GB", "English", "English", true, 1),
            new("fr", "fr-FR", "French", "Fran\u00e7ais", false, 2),
        ];

        public Task<IReadOnlyCollection<SupportedLanguageItem>> GetActiveAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyCollection<SupportedLanguageItem>>(Items);

        public Task<bool> IsActiveAsync(string code, CancellationToken cancellationToken = default)
            => Task.FromResult(Items.Any(i => i.Code == code));
    }

    private static async Task<WebApplication> StartHost()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        builder.Services.AddScoped<ISupportedLanguageReader, FixedReader>();
        builder.Services.AddLanguagesModule();
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        builder.Services.AddDomusMindOpenApi();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapLanguagesEndpoints();
        await app.StartAsync();
        return app;
    }

    [Fact]
    public async Task Anonymous_get_returns_200_with_the_unchanged_json_shape()
    {
        await using var app = await StartHost();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/api/languages");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.EnumerateObject().Select(p => p.Name).Should().Equal("languages");
        var first = doc.RootElement.GetProperty("languages")[0];
        first.EnumerateObject().Select(p => p.Name).Should()
            .Equal("code", "culture", "displayName", "nativeDisplayName", "isDefault", "sortOrder");
        first.GetProperty("code").GetString().Should().Be("en");
        first.GetProperty("isDefault").GetBoolean().Should().BeTrue();
        doc.RootElement.GetProperty("languages").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task OpenApi_keeps_path_verb_tag_and_schema_names()
    {
        await using var app = await StartHost();
        var swagger = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        swagger.Paths.Should().ContainKey("/api/languages");
        var operation = swagger.Paths["/api/languages"].Operations.Should().ContainSingle().Subject;
        operation.Key.ToString().Should().Be("Get");
        operation.Value.Tags.Select(t => t.Name).Should().Equal("Languages");
        operation.Value.Responses.Should().ContainKey("200");
        operation.Value.Responses["200"].Content.Keys.Should().Equal("application/json");
        swagger.Components.Schemas["SupportedLanguagesResponse"].Properties.Keys.Should().Equal("languages");
        swagger.Components.Schemas["SupportedLanguageItem"].Properties.Keys.Should()
            .Equal("code", "culture", "displayName", "nativeDisplayName", "isDefault", "sortOrder");
        swagger.Components.Schemas.Keys.Should().Contain(["SupportedLanguagesResponse", "SupportedLanguageItem"]);
    }
}
