using System.Net;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Lists;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Lists;

public sealed class ListsOpenApiContractTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Public_list_paths_and_verbs_are_unchanged_by_the_module_move()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services => services.AddListsRealtime(),
            configureApp: app => { app.MapListsEndpoints(); return Task.CompletedTask; });
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var operations = swagger.Paths
            .Where(pair => pair.Key.StartsWith("/api/shared-lists", StringComparison.Ordinal))
            .SelectMany(pair => pair.Value.Operations.Keys.Select(verb => (pair.Key, verb)))
            .ToArray();
        operations.Should().BeEquivalentTo(new[]
        {
            ("/api/shared-lists", OperationType.Post),
            ("/api/shared-lists/family/{familyId}", OperationType.Get),
            ("/api/shared-lists/{listId}", OperationType.Get),
            ("/api/shared-lists/{listId}", OperationType.Patch),
            ("/api/shared-lists/{listId}", OperationType.Delete),
            ("/api/shared-lists/{listId}/events", OperationType.Get),
            ("/api/shared-lists/{listId}/items", OperationType.Post),
            ("/api/shared-lists/{listId}/items/{itemId}/toggle", OperationType.Post),
            ("/api/shared-lists/{listId}/items/{itemId}", OperationType.Patch),
            ("/api/shared-lists/{listId}/items/{itemId}", OperationType.Delete),
            ("/api/shared-lists/{listId}/link", OperationType.Patch),
            ("/api/shared-lists/{listId}/link", OperationType.Delete),
            ("/api/shared-lists/linked/calendar-event/{eventId}", OperationType.Post),
            ("/api/shared-lists/by-entity/{entityType}/{entityId}", OperationType.Get),
            ("/api/shared-lists/{listId}/name", OperationType.Patch),
            ("/api/shared-lists/{listId}/items/order", OperationType.Patch),
            ("/api/shared-lists/{listId}/archive", OperationType.Post),
            ("/api/shared-lists/{listId}/restore", OperationType.Post),
            ("/api/shared-lists/{listId}/items/{itemId}/importance", OperationType.Patch),
            ("/api/shared-lists/{listId}/items/{itemId}/temporal", OperationType.Patch),
            ("/api/shared-lists/{listId}/items/{itemId}/temporal", OperationType.Delete),
            ("/api/shared-lists/{listId}/items/{itemId}/context", OperationType.Patch),
        });

        swagger.Components.Schemas.Keys.Should().Contain([
            "CreateListRequest", "AddItemToListRequest", "UpdateListItemRequest", "GetListDetailResponse",
            "SetItemTemporalRequest"]);

        (await host.Client.GetAsync($"/api/shared-lists/{Guid.NewGuid()}")).StatusCode
            .Should().Be(HttpStatusCode.Unauthorized);
    }
}
