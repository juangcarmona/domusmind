using System.Net;
using System.Net.Http.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Api.Tests.Platform;

public sealed class HouseholdAgentAvailabilityTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string FixturePath = "/fixture/household-agent-availability";

    [Fact]
    public async Task Internal_command_requires_an_adult_to_stop_and_a_manager_to_restart()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            configureApp: app =>
            {
                app.MapPost(FixturePath, async (SetHouseholdAgentAvailability.Command input, ICommandDispatcher dispatcher, CancellationToken ct) =>
                    (await dispatcher.Dispatch(input, ct)).ToHttp(_ => Results.NoContent())).RequireAuthorization();
                return Task.CompletedTask;
            });
        using var anonymous = await host.Client.PostAsJsonAsync(FixturePath, new { agent = "owl", enabled = false });
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var outsider = await SetAsync(host, AgentApiHost.Outsider, enabled: false);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var child = await SetAsync(host, AgentApiHost.Carol, enabled: false);
        child.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var stopped = await SetAsync(host, AgentApiHost.Brian, enabled: false);
        stopped.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var adultStart = await SetAsync(host, AgentApiHost.Brian, enabled: true);
        adultStart.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var requestWhileStopped = await SubmitAsync(host, AgentApiHost.Alice);
        requestWhileStopped.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var otherHousehold = await SubmitAsync(host, AgentApiHost.Carol);
        otherHousehold.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var managerStart = await SetAsync(host, AgentApiHost.Alice, enabled: true);
        managerStart.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var freshRequest = await SubmitAsync(host, AgentApiHost.Brian);
        freshRequest.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    private static Task<HttpResponseMessage> SetAsync(AgentApiHost host, Guid user, bool enabled) =>
        host.Client.SendAsync(host.AsMember(HttpMethod.Post, FixturePath, user, new { agent = "owl", enabled }));

    private static Task<HttpResponseMessage> SubmitAsync(AgentApiHost host, Guid user) =>
        host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", user, new { text = "Help me plan" }));
}
