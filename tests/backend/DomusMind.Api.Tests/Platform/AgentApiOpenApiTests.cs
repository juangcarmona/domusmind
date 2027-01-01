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
            "/api/agent/work/{id}/complete",
            "/api/agent/work/{id}/telegram-tools", "/api/agent/work/{id}/fail",
            "/api/agent/work/{id}/gmail/search", "/api/agent/work/{id}/gmail/thread",
            "/api/agent/work/{id}/delegate", "/api/agent/work/{id}/delegations/{key}",
            "/api/agent/work/{id}/skills/{skill}/proposals", "/api/agent/work/{id}/skills/auto-activation",
            "/api/agent/work/{id}/operator-notices");
        var webPaths = swagger.Paths.Keys.Where(p => p.StartsWith("/api/agent-requests", StringComparison.Ordinal)).ToArray();
        webPaths.Should().BeEquivalentTo("/api/agent-requests", "/api/agent-requests/{id}", "/api/agent-requests/{id}/cancel",
            "/api/agent-requests/{id}/plan/cancel", "/api/agent-requests/{id}/plan/confirm", "/api/agent-requests/{id}/shopping/undo", "/api/agent-requests/{id}/shopping/confirm");

        TagsOf(swagger, agentPaths).Should().OnlyContain(t => t == "Agent host");
        TagsOf(swagger, webPaths).Should().OnlyContain(t => t == "Agent requests");
    }

    [Fact]
    public async Task The_skill_routes_are_documented_and_the_proposal_has_no_activation_field()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var platformPaths = swagger.Paths.Keys.Where(p => p.StartsWith("/api/platform/", StringComparison.Ordinal) && !p.StartsWith("/api/platform/triggers", StringComparison.Ordinal)).ToArray();
        platformPaths.Should().BeEquivalentTo(
            "/api/platform/skill-versions/{versionId}/decision", "/api/platform/skills/{skill}/rollback", "/api/platform/skills/{skill}/rollback-preview", "/api/platform/skill-activation",
            "/api/platform/operator-notices", "/api/platform/skills/{skill}/proposals", "/api/platform/skill-proposals/{id}",
            "/api/platform/skill-versions/{versionId}/review");
        var proposal = swagger.Components.Schemas["ProposeSkillVersionRequest"];
        proposal.Properties.Keys.Should().BeEquivalentTo("format", "content", "summary");
    }

    private static string[] TagsOf(Microsoft.OpenApi.Models.OpenApiDocument swagger, IEnumerable<string> paths) =>
        paths.SelectMany(p => swagger.Paths[p].Operations.Values).SelectMany(o => o.Tags.Select(t => t.Name)).ToArray();
}
