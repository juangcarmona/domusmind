using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Platform;

/// <summary>The agent routes are documented as their own group, apart from the web routes of the same module.</summary>
public sealed class AgentApiOpenApiTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task The_agent_group_is_listed_apart_from_the_household_routes()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var agentPaths = swagger.Paths.Keys.Where(p => p.StartsWith("/api/agent/", StringComparison.Ordinal)).ToArray();
        agentPaths.Should().BeEquivalentTo(
            "/api/agent/token", "/api/agent/work/claim", "/api/agent/work/{id}/heartbeat",
            "/api/agent/work/{id}/complete", "/api/agent/work/{id}/fail",
            "/api/agent/work/{id}/delegate", "/api/agent/work/{id}/delegations/{key}");
        var webPaths = swagger.Paths.Keys.Where(p => p.StartsWith("/api/agent-requests", StringComparison.Ordinal)).ToArray();
        webPaths.Should().BeEquivalentTo("/api/agent-requests", "/api/agent-requests/{id}", "/api/agent-requests/{id}/cancel");

        TagsOf(swagger, agentPaths).Should().OnlyContain(t => t == "Agent host");
        TagsOf(swagger, webPaths).Should().OnlyContain(t => t == "Agent requests");
    }

    private static string[] TagsOf(Microsoft.OpenApi.Models.OpenApiDocument swagger, IEnumerable<string> paths) =>
        paths.SelectMany(p => swagger.Paths[p].Operations.Values).SelectMany(o => o.Tags.Select(t => t.Name)).ToArray();
}
