using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Inbox;
using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Inbox;

public sealed class InboxOpenApiContractTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Legacy_paths_and_verbs_remain_available()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app => { app.MapInboxEndpoints(); return Task.CompletedTask; });
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var operations = swagger.Paths
            .Where(pair => pair.Key.StartsWith("/api/inbox", StringComparison.Ordinal))
            .SelectMany(pair => pair.Value.Operations.Keys.Select(verb => (pair.Key, verb)))
            .ToArray();
        operations.Should().BeEquivalentTo(new[]
        {
            ("/api/inbox", OperationType.Get),
            ("/api/inbox", OperationType.Post),
            ("/api/inbox/interpreter", OperationType.Get),
            ("/api/inbox/{id}/interpret", OperationType.Post),
            ("/api/inbox/{id}/proposals/{proposalId}/approve", OperationType.Post),
            ("/api/inbox/{id}/proposals/{proposalId}/refine", OperationType.Post),
            ("/api/inbox/{id}/proposals/{proposalId}/reject", OperationType.Post)
        });

        swagger.Components.Schemas.Keys.Should().Contain([
            "CaptureInboxItemRequest", "RefineInboxProposalRequest"]);

        (await host.Client.GetAsync("/api/inbox")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
