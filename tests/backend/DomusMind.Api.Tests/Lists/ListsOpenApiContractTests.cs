using DomusMind.Api.Controllers;
using DomusMind.Api.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Lists;

public sealed class ListsOpenApiContractTests
{
    [Fact]
    public async Task Public_list_paths_and_verbs_are_pinned_before_the_module_move()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(ListsController).Assembly);
        builder.Services.AddDomusMindOpenApi();
        await using var app = builder.Build();
        app.MapControllers();
        await app.StartAsync();
        var paths = app.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1").Paths;

        AssertOperation(paths, "/api/shared-lists", "Post");
        AssertOperation(paths, "/api/shared-lists/family/{familyId}", "Get");
        AssertOperation(paths, "/api/shared-lists/{listId}", "Get", "Patch", "Delete");
        AssertOperation(paths, "/api/shared-lists/{listId}/events", "Get");
        AssertOperation(paths, "/api/shared-lists/{listId}/items", "Post");
        AssertOperation(paths, "/api/shared-lists/{listId}/items/{itemId}/toggle", "Post");
        AssertOperation(paths, "/api/shared-lists/{listId}/items/{itemId}", "Patch", "Delete");
        AssertOperation(paths, "/api/shared-lists/{listId}/link", "Patch", "Delete");
        AssertOperation(paths, "/api/shared-lists/linked/calendar-event/{eventId}", "Post");
        AssertOperation(paths, "/api/shared-lists/by-entity/{entityType}/{entityId}", "Get");
        AssertOperation(paths, "/api/shared-lists/{listId}/name", "Patch");
        AssertOperation(paths, "/api/shared-lists/{listId}/items/order", "Patch");
        AssertOperation(paths, "/api/shared-lists/{listId}/archive", "Post");
        AssertOperation(paths, "/api/shared-lists/{listId}/restore", "Post");
        AssertOperation(paths, "/api/shared-lists/{listId}/items/{itemId}/importance", "Patch");
        AssertOperation(paths, "/api/shared-lists/{listId}/items/{itemId}/temporal", "Patch", "Delete");
        AssertOperation(paths, "/api/shared-lists/{listId}/items/{itemId}/context", "Patch");
    }

    private static void AssertOperation(Microsoft.OpenApi.Models.OpenApiPaths paths,
        string path, params string[] verbs)
    {
        Assert.True(paths.ContainsKey(path), $"Missing path {path}");
        Assert.Equal(verbs.OrderBy(x => x), paths[path].Operations.Keys
            .Select(x => x.ToString()).OrderBy(x => x));
    }
}
