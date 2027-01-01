using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Agents;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The agent route group (ADR-0022 decision 3): every route about a work item derives the principal from the stored item,
/// refuses a lease that ran out, and never takes the agent or the member from what the agents host sends.
/// </summary>
public sealed class AgentRouteGroupTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static Task<AgentApiHost> StartAsync(AgentApiDatabase database, bool fakeClock = true) =>
        AgentApiHost.StartAsync(database, fakeClock: fakeClock, configureApp: app =>
        {
            var items = app.MapAgentRoutes().MapWorkItemRoutes();
            items.MapPost("/probe", (HttpContext http) =>
            {
                var principal = http.AgentPrincipal();
                return Results.Ok(new { principal.Agent, principal.MemberId, Tools = principal.Tools.Order().ToArray() });
            });
            items.MapPost("/uses-search", () => Results.Ok()).RequireTool(ToolNames.SearchKnowledge);
            items.MapPost("/uses-ask", () => Results.Ok()).RequireTool(ToolNames.AskSpecialist);
            items.MapPost("/uses-unknown", () => Results.Ok()).RequireTool("delete_everything");
            return Task.CompletedTask;
        });

    [Fact]
    public async Task The_claim_names_the_allowed_tools_of_the_stored_agent()
    {
        await using var host = await StartAsync(database);
        await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");

        var claimed = (await host.ClaimAsync())!;

        claimed.AllowedTools.Should().BeEquivalentTo(TelegramToolNames.OfferPlan, ToolNames.AddShopping, ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult, ToolNames.ReadHome, ToolNames.OfferHomeAction, ToolNames.ReadAgenda, ToolNames.RecallRememberedFacts);
    }

    [Fact]
    public async Task The_agent_and_the_member_come_from_the_stored_item_not_from_the_host()
    {
        await using var host = await StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        var claimed = (await host.ClaimAsync())!;
        var request = host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{id}/probe?agent=beaver&member={AgentApiHost.Brian}", claimed.WorkToken,
            new { agent = "beaver", member = AgentApiHost.Brian });
        request.Headers.Add("X-Agent", "beaver");
        request.Headers.Add("X-Member", AgentApiHost.Brian.ToString());

        var response = await host.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("agent").GetString().Should().Be("owl");
        json.RootElement.GetProperty("memberId").GetGuid().Should().Be(AgentApiHost.Alice);
    }

    [Fact]
    public async Task A_tool_outside_the_allowlist_and_an_unknown_tool_are_refused_alike()
    {
        await using var host = await StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        var claimed = (await host.ClaimAsync())!;

        var outside = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/uses-search", claimed.WorkToken));
        var unknown = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/uses-unknown", claimed.WorkToken));
        var allowed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/uses-ask", claimed.WorkToken));

        outside.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        unknown.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await outside.Content.ReadAsStringAsync()).Should().Be(await unknown.Content.ReadAsStringAsync());
        allowed.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task An_expired_lease_is_refused_on_every_item_route_even_with_the_matching_generation()
    {
        await using var host = await StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        var claimed = (await host.ClaimAsync())!;

        host.Clock!.Advance(TimeSpan.FromSeconds(31));
        var heartbeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/heartbeat", claimed.WorkToken));
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claimed.WorkToken, new CompleteWorkRequest("Late")));
        var fail = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/fail", claimed.WorkToken,
            new FailWorkRequest(AgentOutcomeCodes.ModelUnavailable, Retryable: true)));
        var probe = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/probe", claimed.WorkToken));

        heartbeat.StatusCode.Should().Be(HttpStatusCode.Conflict);
        complete.StatusCode.Should().Be(HttpStatusCode.Conflict);
        fail.StatusCode.Should().Be(HttpStatusCode.Conflict);
        probe.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_work_token_cannot_reach_a_web_route_and_a_web_principal_cannot_reach_an_agent_route()
    {
        await using var host = await StartAsync(database);
        var id = await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        var claimed = (await host.ClaimAsync())!;

        var workOnWeb = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, "/api/agent-requests", claimed.WorkToken, new { text = "Sneaky" }));
        var workOnWebRead = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, $"/api/agent-requests/{id}", claimed.WorkToken));
        var webOnAgent = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent/work/{id}/probe", AgentApiHost.Alice));
        var webOnTool = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent/work/{id}/uses-ask", AgentApiHost.Alice));

        workOnWeb.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        workOnWebRead.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        webOnAgent.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        webOnTool.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_token_for_another_item_is_forbidden_on_the_group()
    {
        await using var host = await StartAsync(database);
        await host.PostRequestAsync(AgentApiHost.Alice, "Plan the week");
        var claimed = (await host.ClaimAsync())!;

        var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{Guid.NewGuid()}/probe", claimed.WorkToken));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
