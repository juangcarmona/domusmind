using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

/// <summary>Real Platform queue and HTTP boundaries; node permission/outcome are explicit stand-ins.</summary>
public sealed class IsolatedSuricataAdmissionTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Route = "/api/operator-agents/suricata/isolated";
    private static readonly Guid Node = Guid.Parse("22222222-1111-2222-3333-444444444444");
    private static readonly Guid ReadRevision = Guid.Parse("33333333-1111-2222-3333-444444444444");
    private static readonly Guid Revision = Guid.Parse("44444444-1111-2222-3333-444444444444");

    private sealed class NodeAccess : IOperatorNodeAccess
    {
        public Task<bool> CanReadAsync(Guid nodeId, CancellationToken ct) => Task.FromResult(nodeId == Node);
        public Task<string?> NameAsync(Guid nodeId, CancellationToken ct) => Task.FromResult<string?>(nodeId == Node ? "synthetic-executor" : null);
    }

    private sealed class ExecutionAccess : IOperatorNodeExecutionAccess
    {
        public bool Allowed { get; set; } = true;
        public OperatorNodeExecutionState? State { get; set; }
        public Action? OnRead { get; set; }
        public Task<bool> CanExecuteAsync(Guid nodeId, CancellationToken ct) => Task.FromResult(Allowed && nodeId == Node);
        public Task<OperatorNodeExecutionState?> ReadAsync(Guid rootWorkId, Guid ownerId, CancellationToken ct)
        {
            OnRead?.Invoke();
            return Task.FromResult(State);
        }
    }

    private Task<AgentApiHost> StartAsync(ExecutionAccess executions, bool enabled = true) => AgentApiHost.StartAsync(database,
        settings: new()
        {
            ["Platform:Suricata:OwnerAccountId"] = AgentApiHost.Operator.ToString(),
            ["Platform:Suricata:NodeId"] = Node.ToString(),
            ["Platform:Suricata:Revision"] = ReadRevision.ToString(),
            ["Platform:Suricata:IsolatedRevision"] = enabled ? Revision.ToString() : Guid.Empty.ToString(),
            ["Platform:Operators:UserIds:1"] = AgentApiHost.Alice.ToString()
        }, configureServices: services =>
        {
            services.AddSingleton<IOperatorNodeAccess, NodeAccess>();
            services.AddSingleton<IOperatorNodeExecutionAccess>(executions);
        });

    private static async Task<Guid> AskAsync(AgentApiHost host, string route = Route, Guid? revision = null)
    {
        using var response = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, route + "/requests", AgentApiHost.Operator,
            new NewOperatorQuestion("Inspect only the fixed evidence.", Guid.NewGuid(), revision ?? Revision)));
        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await response.Content.ReadFromJsonAsync<OperatorQuestionAccepted>())!.Id;
    }

    [Fact]
    public async Task Isolated_profile_is_disabled_by_default_while_reading_remains_available()
    {
        await using var host = await StartAsync(new(), enabled: false);
        using var isolated = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, Route, AgentApiHost.Operator));
        isolated.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var send = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, Route + "/requests", AgentApiHost.Operator,
            new NewOperatorQuestion("Inspect", Guid.NewGuid(), Revision)));
        send.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var reading = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/operator-agents/suricata", AgentApiHost.Operator));
        reading.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Explicit_request_has_one_isolated_tool_and_cannot_use_the_reading_profile_routes()
    {
        await using var host = await StartAsync(new());
        var id = await AskAsync(host);
        var claim = (await host.ClaimAsync())!;
        claim.Item.Id.Should().Be(id);
        claim.Item.Kind.Should().Be(IsolatedNodeWork.Kind);
        claim.AllowedTools.Should().Equal(IsolatedNodeWork.Tool);
        claim.Item.MaxAttempts.Should().Be(1);
        claim.Item.Input.Should().NotContain(Node.ToString()).And.NotContain(AgentApiHost.Operator.ToString()).And.NotContain(Revision.ToString());
        using var oldRoute = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"/api/operator-agents/suricata/requests/{id}", AgentApiHost.Operator));
        oldRoute.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var forged = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claim.WorkToken,
            new CompleteWorkRequest("I claim it succeeded, without any node receipt.")));
        forged.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Reading_request_still_has_no_execution_tool_even_when_isolated_profile_is_enabled()
    {
        await using var host = await StartAsync(new());
        await AskAsync(host, "/api/operator-agents/suricata", ReadRevision);
        var claim = (await host.ClaimAsync())!;
        claim.Item.Kind.Should().Be(OperatorNodeWork.Kind);
        claim.AllowedTools.Should().Equal(OperatorNodeWork.ReadTool);
    }

    [Fact]
    public async Task Another_platform_operator_cannot_read_or_cancel_the_owners_execution()
    {
        await using var host = await StartAsync(new());
        var id = await AskAsync(host);
        using var profile = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, Route, AgentApiHost.Alice));
        profile.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Alice));
        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var cancel = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{Route}/requests/{id}/cancel", AgentApiHost.Alice));
        cancel.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cancellation_stays_pending_until_the_node_confirms_stop_and_hides_unconfirmed_interpretation()
    {
        var executions = new ExecutionAccess { State = Snapshot("Running", stopped: false) };
        await using var host = await StartAsync(executions);
        var id = await AskAsync(host);
        await host.ClaimAsync();
        using var cancel = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"{Route}/requests/{id}/cancel", AgentApiHost.Operator));
        cancel.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var pending = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Operator));
        var view = (await pending.Content.ReadFromJsonAsync<OperatorIsolatedQuestionView>())!;
        view.Status.Should().Be("Stopping");
        view.Execution!.Interpretation.Should().BeNull();
        executions.State = Snapshot("Cancelled", stopped: true);
        using var stopped = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Operator));
        (await stopped.Content.ReadFromJsonAsync<OperatorIsolatedQuestionView>())!.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task Revocation_refuses_late_completion_and_new_requests()
    {
        var executions = new ExecutionAccess();
        await using var host = await StartAsync(executions);
        var id = await AskAsync(host);
        var claim = (await host.ClaimAsync())!;
        executions.Allowed = false;
        using var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{id}/complete", claim.WorkToken,
            new CompleteWorkRequest("Late answer.")));
        complete.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var request = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, Route + "/requests", AgentApiHost.Operator,
            new NewOperatorQuestion("Inspect", Guid.NewGuid(), Revision)));
        request.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Profile_change_during_result_read_is_rechecked_before_publication()
    {
        var executions = new ExecutionAccess { State = Snapshot("Succeeded", stopped: true) };
        await using var host = await StartAsync(executions);
        var id = await AskAsync(host);
        executions.OnRead = () =>
        {
            var configuration = host.Services.GetRequiredService<IConfiguration>();
            configuration["Platform:Suricata:IsolatedRevision"] = Guid.NewGuid().ToString();
            ((IConfigurationRoot)configuration).Reload();
        };
        using var read = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Operator));
        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static OperatorNodeExecutionState Snapshot(string state, bool stopped) => new(Guid.NewGuid(), state,
        false, stopped, DateTimeOffset.UtcNow.AddSeconds(15), Node, Node, "2.1.0", "[]", "Unconfirmed fixture text", []);
}
