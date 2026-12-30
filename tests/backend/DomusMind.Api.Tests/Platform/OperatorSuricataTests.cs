using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Controllers;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

/// <summary>UC-ASK-OPERATOR-SURICATA: real agent queue, Operation store and HTTP boundaries; synthetic node observations.</summary>
public sealed class OperatorSuricataTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Route = "/api/operator-agents/suricata";
    private static readonly Guid Node = Guid.Parse("99999999-1111-2222-3333-444444444444");
    private static readonly Guid Revision = Guid.Parse("88888888-1111-2222-3333-444444444444");

    private async Task<AgentApiHost> StartAsync()
    {
        var operation = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["ConnectionStrings:domusmind"] = database.ConnectionString }).Build();
        return await AgentApiHost.StartAsync(database, settings: new() {
            ["Platform:Suricata:OwnerAccountId"] = AgentApiHost.Operator.ToString(),
            ["Platform:Suricata:NodeId"] = Node.ToString(), ["Platform:Suricata:Revision"] = Revision.ToString()
        }, configureServices: services => {
            services.AddControllers().AddApplicationPart(typeof(FamilyAgentsController).Assembly);
            services.AddOperationModule(operation);
            services.AddOperationPersistence(operation);
        }, configureApp: async app => {
            app.MapControllers();
            app.MapOperationEndpoints();
            await OperationModule.MigrateOperationAsync(app.Services, CancellationToken.None);
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            await db.Database.ExecuteSqlRawAsync("TRUNCATE operation.observations, operation.node_requests, operation.node_grants, operation.enrolment_tokens, operation.change_confirmations, operation.nodes CASCADE");
            db.Nodes.Add(new OperationNode { Id = Node, Name = "synthetic-node", State = NodeState.Enabled });
            await db.SaveChangesAsync();
            foreach (var capability in OperatorNodeWork.Readings)
                await new GrantCapability.Handler(db, TimeProvider.System).Handle(
                    new(Node, capability, (await db.Capabilities.SingleAsync(c => c.Id == capability)).DefinitionHash, "test-operator"), CancellationToken.None);
        });
    }

    private static async Task<Guid> AskAsync(AgentApiHost host, Guid? requestId = null)
    {
        using var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, Route + "/requests", AgentApiHost.Operator,
            new NewOperatorQuestion("How is the node?", requestId ?? Guid.NewGuid(), Revision)));
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await response.Content.ReadFromJsonAsync<OperatorQuestionAccepted>())!.Id;
    }

    [Fact]
    public async Task Owner_gets_only_the_fixed_tool_and_other_accounts_and_family_paths_are_refused()
    {
        await using var host = await StartAsync();
        foreach (var other in new[] { AgentApiHost.Alice, AgentApiHost.Brian, AgentApiHost.Outsider })
        {
            using var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, Route, other));
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            using var send = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, Route + "/requests", other,
                new NewOperatorQuestion("Inspect", Guid.NewGuid(), Revision)));
            send.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
        using var family = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice,
            new { text = "Inspect", agent = "suricata" }));
        family.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var key = Guid.NewGuid();
        var id = await AskAsync(host, key);
        (await AskAsync(host, key)).Should().Be(id);
        var claim = (await host.ClaimAsync())!;
        claim.Item.Kind.Should().Be(OperatorNodeWork.Kind);
        claim.AllowedTools.Should().Equal(OperatorNodeWork.ReadTool);
        claim.Item.Input.Should().NotContain(Node.ToString()).And.NotContain(AgentApiHost.Operator.ToString());
        using var action = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, "/api/agent/operation/nodes", claim.WorkToken));
        action.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var otherRead = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Alice));
        otherRead.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Reading_batch_is_idempotent_bound_to_one_node_and_returns_sources_and_times()
    {
        await using var host = await StartAsync();
        await AskAsync(host);
        var claim = (await host.ClaimAsync())!;
        for (var i = 0; i < 2; i++)
        {
            using var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, ReadOperatorNode.Path, claim.WorkToken));
            response.EnsureSuccessStatusCode();
            (await response.Content.ReadFromJsonAsync<NodeDiagnosisResponse>())!.Status.Should().Be("Pending");
        }
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            var requests = await db.Requests.ToListAsync();
            requests.Should().HaveCount(3).And.OnlyContain(q => q.NodeId == Node && q.ConfirmationId == null);
            requests.Select(q => q.CapabilityId).Should().BeEquivalentTo(OperatorNodeWork.Readings);
            var claimed = await scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandDispatcher>()
                .Dispatch(new ClaimRequests.Command(Node), CancellationToken.None);
            claimed.Requests.Should().HaveCount(3);
            foreach (var reading in claimed.Requests)
                await new ReportResult.Handler(db, TimeProvider.System).Handle(new(Node,
                    DomusMind.Api.Tests.Operation.OperationFixture.ResultFor(reading, observedAt: DateTimeOffset.UtcNow)), CancellationToken.None);
        }
        using var result = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, ReadOperatorNode.Path, claim.WorkToken));
        var evidence = (await result.Content.ReadFromJsonAsync<NodeDiagnosisResponse>())!;
        evidence.Status.Should().Be("Complete");
        evidence.Node.Should().Be("synthetic-node");
        evidence.Readings.Should().OnlyContain(r => r.Source != null && r.ObservedAt != null && r.AgeSeconds >= 0);
        using var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken,
            new CompleteWorkRequest("Synthetic evidence only.")));
        complete.StatusCode.Should().Be(HttpStatusCode.OK);
        using var repeat = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken,
            new CompleteWorkRequest("Synthetic evidence only.")));
        repeat.StatusCode.Should().Be(HttpStatusCode.OK);
        using var lateRead = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, ReadOperatorNode.Path, claim.WorkToken));
        lateRead.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("/api/agent/operation/nodes/{node}/changes/proposals", HttpStatusCode.Forbidden)]
    [InlineData("/api/agent/operation/nodes/{node}/changes", HttpStatusCode.Forbidden)]
    [InlineData("/api/operation/nodes/{node}/changes/confirmations", HttpStatusCode.Unauthorized)]
    public async Task Readonly_work_cannot_propose_request_or_confirm_a_machine_change(string path, HttpStatusCode expected)
    {
        await using var host = await StartAsync();
        await AskAsync(host);
        var claim = (await host.ClaimAsync())!;
        using var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            path.Replace("{node}", Node.ToString()), claim.WorkToken, new {
                capabilityId = "restart-service", arguments = new { unit = "outside-policy.service" },
                confirmationId = Guid.NewGuid(), changeText = "Restart a service."
            }));
        response.StatusCode.Should().Be(expected);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        (await db.Requests.CountAsync()).Should().Be(0);
        (await db.Confirmations.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Revocation_blocks_tool_calls_and_late_successful_completion()
    {
        await using var host = await StartAsync();
        await AskAsync(host);
        var claim = (await host.ClaimAsync())!;
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            var grant = await db.Grants.FirstAsync(g => g.NodeId == Node);
            db.Grants.Remove(grant);
            await db.SaveChangesAsync();
        }
        using var read = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, ReadOperatorNode.Path, claim.WorkToken));
        read.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken,
            new CompleteWorkRequest("Should not publish.")));
        complete.IsSuccessStatusCode.Should().BeFalse();
    }

    [Fact]
    public async Task Cancelled_work_cannot_start_queued_node_reads_or_publish_an_answer()
    {
        await using var host = await StartAsync();
        var id = await AskAsync(host);
        var claim = (await host.ClaimAsync())!;
        using var read = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, ReadOperatorNode.Path, claim.WorkToken));
        read.EnsureSuccessStatusCode();
        using var cancel = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{Route}/requests/{id}/cancel", AgentApiHost.Operator));
        cancel.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var scope = host.Services.CreateScope();
        var requests = await scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandDispatcher>()
            .Dispatch(new ClaimRequests.Command(Node), CancellationToken.None);
        requests.Requests.Should().BeEmpty();
        using var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claim.WorkToken,
            new CompleteWorkRequest("Must not publish.")));
        complete.IsSuccessStatusCode.Should().BeFalse();
        using var view = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Operator));
        var turn = (await view.Content.ReadFromJsonAsync<OperatorQuestionView>())!;
        turn.Status.Should().Be("cancelled");
        turn.Answer.Should().BeNull();
    }
}
