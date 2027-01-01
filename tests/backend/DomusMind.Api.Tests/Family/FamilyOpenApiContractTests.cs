using System.Net;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Family;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace DomusMind.Api.Tests.Family;

public sealed class FamilyOpenApiContractTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Family_paths_and_verbs_remain_available_and_authorized()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app => { app.MapFamilyEndpoints(); return Task.CompletedTask; });
        var swagger = host.Services.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");

        var operations = swagger.Paths
            .Where(pair => pair.Key.StartsWith("/api/families", StringComparison.Ordinal))
            .SelectMany(pair => pair.Value.Operations.Keys.Select(verb => (pair.Key, verb)))
            .ToArray();
        operations.Should().BeEquivalentTo(new[]
        {
            ("/api/families", OperationType.Post),
            ("/api/families/mine", OperationType.Get),
            ("/api/families/{familyId}", OperationType.Get),
            ("/api/families/{familyId}/leave", OperationType.Post),
            ("/api/families/{familyId}/leave", OperationType.Put),
            ("/api/families/{familyId}/leave", OperationType.Delete),
            ("/api/families/{familyId}/members", OperationType.Get),
            ("/api/families/{familyId}/members", OperationType.Post),
            ("/api/families/{familyId}/members/invite", OperationType.Post),
            ("/api/families/{familyId}/members/{memberId}", OperationType.Get),
            ("/api/families/{familyId}/members/{memberId}", OperationType.Put),
            ("/api/families/{familyId}/members/{memberId}/activity", OperationType.Get),
            ("/api/families/{familyId}/members/{memberId}/disable-access", OperationType.Post),
            ("/api/families/{familyId}/members/{memberId}/enable-access", OperationType.Post),
            ("/api/families/{familyId}/members/{memberId}/link-account", OperationType.Post),
            ("/api/families/{familyId}/members/{memberId}/profile", OperationType.Patch),
            ("/api/families/{familyId}/members/{memberId}/provision-access", OperationType.Post),
            ("/api/families/{familyId}/members/{memberId}/regenerate-password", OperationType.Post),
            ("/api/families/{familyId}/onboarding", OperationType.Post),
            ("/api/families/{familyId}/settings", OperationType.Put),
            ("/api/families/{familyId}/settings/time-zone", OperationType.Put),
            ("/api/families/{familyId}/timeline", OperationType.Get),
            ("/api/families/{familyId}/timeline/enriched", OperationType.Get),
            ("/api/families/{familyId}/weekly-grid", OperationType.Get),
        });

        (await host.Client.GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.GetAsync("/api/families/" + Guid.NewGuid())).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.PostAsync("/api/families", null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
