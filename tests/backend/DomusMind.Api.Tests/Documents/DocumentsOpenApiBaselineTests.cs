using DomusMind.Api.OpenApi;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;
using System.Text.Json;

namespace DomusMind.Api.Tests.Documents;

public sealed class DocumentsOpenApiBaselineTests
{
    [Fact]
    public void Document_response_and_request_json_shapes_are_pinned_before_the_module_move()
    {
        static string[] Names<T>(T value)
        {
            using var json = JsonDocument.Parse(JsonSerializer.Serialize(value,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            return json.RootElement.EnumerateObject().Select(property => property.Name).ToArray();
        }

        Names(new DocumentModel(Guid.Empty, "Synthetic", "test", "pdf", "ready",
            DateTime.UnixEpoch, 1, 1, 10, null, true, [], null, null, null, false,
            true, false, null, null)).Should().BeEquivalentTo(
            "id", "title", "provenance", "kind", "state", "updatedAtUtc", "version",
            "revision", "bytes", "externalUrl", "canManage", "readerIds", "assetId",
            "searchState", "searchError", "canRevokeTelegramSearch", "isFamilyDocument",
            "shareWithWholeFamily", "ownerId", "synopsis");
        Names(new RegisterDocumentReferenceRequest(Guid.Empty, "Synthetic", "test", "https://example.invalid"))
            .Should().BeEquivalentTo("requestId", "title", "provenance", "url", "familyDocument");
        Names(new DocumentQuestionRequest("Synthetic?", null, null, null)).Should().BeEquivalentTo(
            "question", "locale", "documentId", "fileRevision");
        Names(new TelegramDocumentImportsModel(true, "synthetic_bot", [
            new TelegramDocumentImportModel(Guid.Empty, "Stored", null, DateTime.UnixEpoch)])).Should()
            .BeEquivalentTo("available", "botUsername", "imports");
        Names(new DocumentSynopsisModel("ready", "Synthetic", "manual", 1, 2, null)).Should()
            .BeEquivalentTo("state", "text", "source", "fileRevision", "version", "generatedAtUtc");
        Names(new UpdateDocumentSynopsisRequest(1, 2, 3, "Synthetic")).Should()
            .BeEquivalentTo("fileRevision", "expectedDocumentVersion", "expectedSynopsisVersion", "text");
    }

    [Fact]
    public void Every_document_endpoint_requires_authorization_and_no_controller_remains()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().ToArray();

        routes.Should().HaveCount(19);
        routes.Should().OnlyContain(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() != null);
        typeof(DomusMind.Api.Auth.BffRequestBoundary).Assembly.GetTypes().Select(type => type.Name)
            .Should().NotContain(["DocumentsController", "DocumentsContentIndexController"]);
    }

    [Fact]
    public void Mutating_document_endpoints_keep_their_size_limits_and_are_guarded_by_the_request_boundary()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().ToArray();

        var uploads = routes.Where(endpoint => endpoint.RoutePattern.RawText!.EndsWith("/pdf", StringComparison.Ordinal)
            && endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Any(method => method is "POST" or "PUT")).ToArray();
        uploads.Should().HaveCount(2);
        uploads.Should().OnlyContain(endpoint => endpoint.Metadata.GetMetadata<Microsoft.AspNetCore.Http.Metadata.IRequestSizeLimitMetadata>()!
            .MaxRequestBodySize == (long)DocumentPilotLimits.RequestBytes);
        // Cookie requests to every non-GET route are checked by BffRequestBoundary, which sees minimal endpoints too.
        routes.Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Any(method =>
            method is not ("GET" or "HEAD" or "OPTIONS"))).Should().HaveCount(12);
    }

    [Fact]
    public async Task Document_paths_and_methods_are_pinned_before_the_module_move()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        builder.Services.AddAuthentication();
        builder.Services.AddAuthorization();
        builder.Services.AddControllers()
            .AddApplicationPart(typeof(DomusMind.Api.Controllers.FamilyStorageController).Assembly);
        builder.Services.AddDomusMindOpenApi();
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        app.MapControllers();
        await app.StartAsync();

        var imports = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Single(endpoint => endpoint.RoutePattern.RawText ==
                "/api/families/{familyId:guid}/documents/telegram-imports");
        imports.Metadata.GetMetadata<IAuthorizeData>().Should().NotBeNull();

        var storage = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Single(endpoint => endpoint.RoutePattern.RawText?.TrimStart('/') ==
                "api/families/{familyId:guid}/documents/storage");
        storage.Metadata.GetMetadata<IAuthorizeData>().Should().NotBeNull();
        storage.Metadata.GetMetadata<DomusMind.Api.Auth.ValidateBffAntiForgeryTokenAttribute>().Should().NotBeNull();

        var swagger = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        var actual = swagger.Paths
            .Where(path => path.Key.Contains("/documents", StringComparison.Ordinal))
            .SelectMany(path => path.Value.Operations.Keys.Select(method => $"{method.ToString().ToUpperInvariant()} {path.Key}"));

        actual.Should().BeEquivalentTo(
            "GET /api/families/{familyId}/documents/status",
            "PUT /api/families/{familyId}/documents/storage",
            "GET /api/families/{familyId}/documents",
            "GET /api/families/{familyId}/documents/{documentId}",
            "POST /api/families/{familyId}/documents/pdf",
            "POST /api/families/{familyId}/documents/external",
            "PUT /api/families/{familyId}/documents/{documentId}/pdf",
            "PUT /api/families/{familyId}/documents/{documentId}/readers",
            "PUT /api/families/{familyId}/documents/{documentId}/asset",
            "DELETE /api/families/{familyId}/documents/{documentId}/telegram-search",
            "DELETE /api/families/{familyId}/documents/{documentId}",
            "GET /api/families/{familyId}/documents/{documentId}/pdf",
            "GET /api/families/{familyId}/documents/{documentId}/index",
            "POST /api/families/{familyId}/documents/{documentId}/index",
            "POST /api/families/{familyId}/documents/{documentId}/index/refresh",
            "POST /api/families/{familyId}/documents/search/content",
            "POST /api/families/{familyId}/documents/questions",
            "GET /api/families/{familyId}/documents/{documentId}/synopsis",
            "PUT /api/families/{familyId}/documents/{documentId}/synopsis",
            "GET /api/families/{familyId}/documents/telegram-imports");
    }

    [Fact]
    public void Moved_synopsis_endpoints_require_authorization()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Where(endpoint => endpoint.RoutePattern.RawText ==
                "/api/families/{familyId:guid}/documents/{documentId:guid}/synopsis").ToArray();

        routes.Should().HaveCount(2);
        routes.Should().OnlyContain(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() != null);
    }

    [Fact]
    public void Moved_question_endpoint_requires_authorization_and_keeps_its_size_limit()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var route = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Single(endpoint => endpoint.RoutePattern.RawText ==
                "/api/families/{familyId:guid}/documents/questions");

        route.Metadata.GetMetadata<IAuthorizeData>().Should().NotBeNull();
        route.Metadata.GetMetadata<Microsoft.AspNetCore.Http.Metadata.IRequestSizeLimitMetadata>()!
            .MaxRequestBodySize.Should().Be(16 * 1024);
    }

    [Fact]
    public void Moved_delete_endpoint_requires_authorization()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var route = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Single(endpoint => endpoint.RoutePattern.RawText ==
                "/api/families/{familyId:guid}/documents/{documentId:guid}" && endpoint.Metadata
                    .GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("DELETE") == true);

        route.Metadata.GetMetadata<IAuthorizeData>().Should().NotBeNull();
    }

    [Fact]
    public void Moved_status_endpoint_requires_authorization()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var route = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Single(endpoint => endpoint.RoutePattern.RawText ==
                "/api/families/{familyId:guid}/documents/status");

        route.Metadata.GetMetadata<IAuthorizeData>().Should().NotBeNull();
    }

    [Fact]
    public void Moved_read_endpoints_require_authorization()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddScoped<IQueryDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICommandDispatcher>(_ => throw new NotImplementedException());
        builder.Services.AddScoped<ICurrentUser>(_ => throw new NotImplementedException());
        using var app = builder.Build();
        app.MapDocumentsEndpoints();
        var routes = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>().Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!
                .HttpMethods.Contains("GET") && new[]
            {
                "/api/families/{familyId:guid}/documents",
                "/api/families/{familyId:guid}/documents/{documentId:guid}",
                "/api/families/{familyId:guid}/documents/{documentId:guid}/pdf",
            }.Contains(endpoint.RoutePattern.RawText)).ToArray();

        routes.Should().HaveCount(3);
        routes.Should().OnlyContain(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() != null);
    }
}
