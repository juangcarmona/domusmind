using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Agents.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// ADR-0022 decisions 3 and 4: the agent route group requires the work token and the gate decides from the token subject.
/// The registered gate refuses every agent that does not hold the operate_nodes tool; a fake gate stands for the operator's own agent.
/// </summary>
public sealed class AgentEndpointTests
{
    private const string Unit = "media-sync.service";
    private const string Base = "/api/agent/operation";

    private sealed class FakeGate(string? agent) : IOperatorAgentGate
    {
        public ValueTask<string?> OperatorAgentAsync(WorkTokenSubject? subject, CancellationToken cancellationToken) => ValueTask.FromResult(agent);
    }

    private static readonly FakeGate OperatorAgent = new("operator-agent");
    private static readonly FakeGate FamilyCaller = new(null);

    private static async Task<(Guid Node, string Fingerprint)> EnrolledNode(NodeEndpointHost host, params string[] grants)
    {
        await using var scope = host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var time = host.Time;
        var node = (await new RegisterNode.Handler(db, time).Handle(new RegisterNode.Command("node-a"), CancellationToken.None)).NodeId;
        var token = await new CreateEnrolmentToken.Handler(db, time, Microsoft.Extensions.Options.Options.Create(new OperationOptions()))
            .Handle(new CreateEnrolmentToken.Command(node), CancellationToken.None);
        await new Enrol.Handler(db, time).Handle(new Enrol.Command(token.Token, "node-a", OperationFixture.FingerprintA), CancellationToken.None);
        foreach (var grant in grants)
        {
            var capability = await db.Capabilities.SingleAsync(c => c.Id == grant);
            await new GrantCapability.Handler(db, time).Handle(new GrantCapability.Command(node, grant, capability.DefinitionHash, "operator"), CancellationToken.None);
        }

        return (node, OperationFixture.FingerprintA);
    }

    private static async Task<HttpResponseMessage> Post(NodeEndpointHost host, string path, object body)
    {
        using var client = host.WorkClient();
        return await client.PostAsJsonAsync(path, body);
    }

    private static async Task<string> Code(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("code").GetString()!;

    private static async Task<Guid> Confirm(NodeEndpointHost host, Guid node)
    {
        await using var scope = host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var args = new Dictionary<string, string> { ["unit"] = Unit };
        var text = (await new ProposeChange.Handler(db).Handle(new ProposeChange.Query(node, NodeCatalogue.RestartService, args), CancellationToken.None)).ChangeText;
        return (await new ConfirmChange.Handler(db, host.Time).Handle(
            new ConfirmChange.Command(node, NodeCatalogue.RestartService, args, text, "operator"), CancellationToken.None)).ConfirmationId;
    }

    public static TheoryData<string, string> AgentCalls => new()
    {
        { "GET", Base + "/nodes" },
        { "POST", Base + "/nodes/{node}/readings" },
        { "POST", Base + "/nodes/{node}/changes/proposals" },
        { "POST", Base + "/nodes/{node}/changes" },
    };

    [Theory]
    [MemberData(nameof(AgentCalls))]
    public async Task With_the_default_gate_every_agent_call_is_refused_and_nothing_is_queued(string method, string path)
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var (node, _) = await EnrolledNode(host, NodeCatalogue.Uptime, NodeCatalogue.RestartService);
        using var client = host.WorkClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path.Replace("{node}", node.ToString()))
        {
            Content = method == "POST" ? JsonContent.Create(new { capabilityId = "uptime", arguments = new Dictionary<string, string>() }) : null
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Code(response)).Should().Be(OperationCodes.CanOnlyObserve);
        await using var db = host.NewContext();
        (await db.Requests.CountAsync()).Should().Be(0);
    }

    private sealed class FixedAuthority(params string[] tools) : IAgentAuthority
    {
        public WorkTokenSubject? Seen { get; private set; }

        public Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken cancellationToken)
        {
            Seen = subject;
            var grant = new RequestGrant(subject!.ItemId, Guid.NewGuid(), tools.ToHashSet());
            return Task.FromResult(AgentDerivation.Allowed(new AgentPrincipal(subject.ItemId, subject.Generation, subject.ItemId, "ops-agent", grant.MemberId, grant, tools.ToHashSet())));
        }
    }

    [Fact]
    public async Task A_call_without_a_work_token_is_unauthorized_and_reaches_no_gate()
    {
        await using var host = await NodeEndpointHost.StartAsync(OperatorAgent);
        using var client = new HttpClient { BaseAddress = host.MainBase };

        var response = await client.GetAsync(Base + "/nodes");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_real_gate_refuses_a_family_agent_whose_tools_do_not_include_operating_nodes()
    {
        var authority = new FixedAuthority(ToolNames.SearchKnowledge);
        await using var host = await NodeEndpointHost.StartAsync(authority: authority);
        using var client = host.WorkClient();

        var response = await client.GetAsync(Base + "/nodes");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Code(response)).Should().Be(OperationCodes.CanOnlyObserve);
        authority.Seen.Should().Be(NodeEndpointHost.Subject, "the gate decides from the subject of the work token");
    }

    [Fact]
    public async Task The_real_gate_admits_the_agent_derived_from_the_token_and_records_it_as_the_requester()
    {
        await using var host = await NodeEndpointHost.StartAsync(authority: new FixedAuthority(ToolNames.OperateNodes));
        var (node, _) = await EnrolledNode(host, NodeCatalogue.Uptime);

        var response = await Post(host, $"{Base}/nodes/{node}/readings", new { capabilityId = NodeCatalogue.Uptime, arguments = new Dictionary<string, string>() });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await using var db = host.NewContext();
        (await db.Requests.SingleAsync()).RequestedBy.Should().Be("ops-agent");
    }

    [Fact]
    public async Task A_family_caller_is_told_the_product_can_only_observe()
    {
        await using var host = await NodeEndpointHost.StartAsync(FamilyCaller);
        var (node, _) = await EnrolledNode(host, NodeCatalogue.RestartService);

        var response = await Post(host, $"{Base}/nodes/{node}/changes", new
        {
            capabilityId = NodeCatalogue.RestartService,
            arguments = new Dictionary<string, string> { ["unit"] = Unit },
            confirmationId = Guid.NewGuid()
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("can only observe");
        await using var db = host.NewContext();
        (await db.Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_reading_needs_a_grant()
    {
        await using var host = await NodeEndpointHost.StartAsync(OperatorAgent);
        var (node, _) = await EnrolledNode(host);

        var response = await Post(host, $"{Base}/nodes/{node}/readings", new { capabilityId = NodeCatalogue.Uptime, arguments = new Dictionary<string, string>() });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Code(response)).Should().Be(OperationCodes.GrantNotUsable);
        await using var db = host.NewContext();
        (await db.Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_granted_reading_is_queued_for_the_calling_agent()
    {
        await using var host = await NodeEndpointHost.StartAsync(OperatorAgent);
        var (node, _) = await EnrolledNode(host, NodeCatalogue.Uptime);

        var response = await Post(host, $"{Base}/nodes/{node}/readings", new { capabilityId = NodeCatalogue.Uptime, arguments = new Dictionary<string, string>() });

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        await using var db = host.NewContext();
        (await db.Requests.SingleAsync()).RequestedBy.Should().Be("operator-agent");
    }

    [Fact]
    public async Task A_change_needs_a_live_confirmation_for_the_exact_change_and_uses_it_once()
    {
        await using var host = await NodeEndpointHost.StartAsync(OperatorAgent);
        var (node, _) = await EnrolledNode(host, NodeCatalogue.RestartService);
        var args = new Dictionary<string, string> { ["unit"] = Unit };

        var proposal = await Post(host, $"{Base}/nodes/{node}/changes/proposals", new { capabilityId = NodeCatalogue.RestartService, arguments = args });
        proposal.StatusCode.Should().Be(HttpStatusCode.OK);
        (await proposal.Content.ReadAsStringAsync()).Should().Contain(Unit);

        var unconfirmed = await Post(host, $"{Base}/nodes/{node}/changes",
            new { capabilityId = NodeCatalogue.RestartService, arguments = args, confirmationId = Guid.NewGuid() });
        unconfirmed.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Code(unconfirmed)).Should().Be(OperationCodes.ConfirmationNotFound);

        var confirmation = await Confirm(host, node);
        var change = new { capabilityId = NodeCatalogue.RestartService, arguments = args, confirmationId = confirmation };
        var queued = await Post(host, $"{Base}/nodes/{node}/changes", change);
        var again = await Post(host, $"{Base}/nodes/{node}/changes", change);

        queued.StatusCode.Should().Be(HttpStatusCode.Accepted);
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Code(again)).Should().Be(OperationCodes.ConfirmationUsed);
        await using var db = host.NewContext();
        (await db.Requests.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Confirming_is_an_operator_call_and_the_agent_group_cannot_confirm()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var endpoints = host.App.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        var confirm = endpoints.Where(e => e.RoutePattern.RawText!.Contains("confirmations", StringComparison.Ordinal)).ToList();

        confirm.Should().ContainSingle();
        confirm[0].RoutePattern.RawText.Should().StartWith("/api/operation/");
        confirm[0].Metadata.GetOrderedMetadata<IAuthorizeData>().Should().Contain(a => a.Policy == OperationPolicies.Operator);
        endpoints.Where(e => e.RoutePattern.RawText!.StartsWith(Base, StringComparison.Ordinal))
            .Should().NotBeEmpty().And.OnlyContain(e => !e.RoutePattern.RawText!.Contains("confirm", StringComparison.Ordinal));
    }
}
