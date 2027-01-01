using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Api.Tests.Languages;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Actions;
using DomusMind.Node.Polling;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;
using DomusMind.Node.Reporting;
using DomusMind.Node.Telemetry;
using DomusMind.Node.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// The real node program (poller, readers, action runner, fake unit control) against the real Operation module on a
/// migrated PostgreSQL database, over mutual TLS with a runtime-generated CA. All names and values are synthetic.
/// </summary>
public sealed partial class NodeCoreEndToEndPostgreSqlTests
{
    private const string Base = "/api/agent/operation";
    private const string Unit = Samples.Unit;

    private sealed class AllowGate : IOperatorAgentGate
    {
        public ValueTask<string?> OperatorAgentAsync(WorkTokenSubject? subject, CancellationToken cancellationToken) =>
            ValueTask.FromResult<string?>("operator-agent");
    }

    private sealed class World : IAsyncDisposable
    {
        private readonly string admin;
        private readonly IUnitControl? unitControl;
        private readonly string? journal;
        private readonly string unit;
        private readonly string? policyPath;
        private readonly string name = $"operation_e2e_{Guid.NewGuid():N}";
        private NodeFiles files = null!;
        private System.Security.Cryptography.X509Certificates.X509Certificate2 certificate = null!;

        public NodeEndpointHost Host { get; private set; } = null!;
        public FakeUnitControl Units { get; } = new();
        public InMemoryStore Store { get; } = new();
        public Guid NodeId { get; private set; }
        public RequestPoller Poller { get; private set; } = null!;

        private World(string admin, IUnitControl? unitControl, string? journal, string unit, string? policyPath)
        {
            this.admin = admin;
            this.unitControl = unitControl;
            this.journal = journal;
            this.unit = unit;
            this.policyPath = policyPath;
        }

        public static async Task<World> StartAsync(IUnitControl? unitControl = null, string? journal = null, string unit = Unit, string? policyPath = null)
        {
            var world = new World(await PostgreSqlServer.AdminConnectionStringAsync(), unitControl, journal, unit, policyPath);
            await world.ExecuteAsync($"CREATE DATABASE \"{world.name}\"");
            var connection = new NpgsqlConnectionStringBuilder(world.admin) { Database = world.name }.ConnectionString;
            world.Host = await NodeEndpointHost.StartAsync(new AllowGate(), connection);
            world.certificate = world.Host.Ca.IssueClient("node-a");
            world.files = new NodeFiles(world.Host.Ca.Certificate, world.certificate, world.Host.NodeBase.ToString());
            world.BuildPoller();
            return world;
        }

        private void BuildPoller()
        {
            var reporter = new ResultReporter("node-a", Host.Time, new NodeMetrics(), NullLogger.Instance);
            var controls = unitControl ?? Units;
            IIdempotencyStore idempotency = journal is null ? Store : new FileIdempotencyStore(journal);
            var executor = new RequestExecutor(new ReadingRunner(new FakeProbe(), controls, reporter), new ActionRunner(controls, idempotency, reporter),
                new DomusMind.Node.Recipes.RecipeRunner(controls, idempotency, reporter, TimeProvider.System));
            Poller = new RequestPoller(new CoreClient(files.CreateClient()), () => policyPath is null ? Samples.State(unit) : PolicyLoader.Load(policyPath), executor, new NodeMetrics(),
                new Backoff(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(60), () => 1.0), TimeSpan.FromSeconds(30),
                (_, _) => Task.CompletedTask, () => 42.5, () => { }, NullLogger.Instance);
        }

        public async Task EnrolAsync()
        {
            await using var scope = Host.App.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            NodeId = (await new RegisterNode.Handler(db, Host.Time).Handle(new RegisterNode.Command("node-a"), CancellationToken.None)).NodeId;
            var token = await new CreateEnrolmentToken.Handler(db, Host.Time, Microsoft.Extensions.Options.Options.Create(new OperationOptions()))
                .Handle(new CreateEnrolmentToken.Command(NodeId), CancellationToken.None);
            await new CoreClient(files.CreateClient()).EnrolAsync(token.Token, "node-a", CancellationToken.None);
        }

        public async Task GrantAsync(string capabilityId)
        {
            await using var db = Host.NewContext();
            var capability = await db.Capabilities.SingleAsync(c => c.Id == capabilityId);
            await new GrantCapability.Handler(db, Host.Time).Handle(
                new GrantCapability.Command(NodeId, capabilityId, capability.DefinitionHash, "operator"), CancellationToken.None);
        }

        public async Task<HttpResponseMessage> AgentPostAsync(string path, object body)
        {
            using var client = Host.WorkClient();
            return await client.PostAsJsonAsync($"{Base}/nodes/{NodeId}/{path}", body);
        }

        /// <summary>The operator's one confirmation of exactly this restart, as the web would record it.</summary>
        public async Task<Guid> ConfirmRestartAsync(string unit = Unit)
        {
            await using var db = Host.NewContext();
            var args = new Dictionary<string, string> { ["unit"] = unit };
            var text = (await new ProposeChange.Handler(db).Handle(new ProposeChange.Query(NodeId, NodeCatalogue.RestartService, args), CancellationToken.None)).ChangeText;
            return (await new ConfirmChange.Handler(db, Host.Time).Handle(
                new ConfirmChange.Command(NodeId, NodeCatalogue.RestartService, args, text, "operator"), CancellationToken.None)).ConfirmationId;
        }

        public Task<HttpResponseMessage> RequestRestartAsync(Guid confirmation, string unit = Unit) =>
            AgentPostAsync("changes", new { capabilityId = NodeCatalogue.RestartService, arguments = new Dictionary<string, string> { ["unit"] = unit }, confirmationId = confirmation });

        public async Task<JsonElement> NodeSummaryAsync()
        {
            using var client = Host.WorkClient();
            var nodes = JsonDocument.Parse(await client.GetStringAsync($"{Base}/nodes")).RootElement.GetProperty("nodes");
            return nodes.EnumerateArray().Single().Clone();
        }

        public async Task<List<NodeWorkRequest>> RequestsAsync()
        {
            await using var db = Host.NewContext();
            return await db.Requests.AsNoTracking().OrderBy(r => r.CreatedAt).ToListAsync();
        }

        private async Task ExecuteAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(admin);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            files.Dispose();
            await Host.DisposeAsync();
            certificate.Dispose();
            PostgreSqlServer.ClearPool(new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString);
            await ExecuteAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Enrol_read_refuse_restart_without_grant_then_run_a_confirmed_restart_once()
    {
        await using var world = await World.StartAsync();
        await world.EnrolAsync();
        await using (var db = world.Host.NewContext())
        {
            var node = await db.Nodes.SingleAsync();
            node.State.Should().Be(NodeState.Enabled);
            node.CertificateFingerprint.Should().NotBeNullOrEmpty();
        }

        // An enrolled node that has been seen but never observed is shown as last seen, with no reading, never as running.
        var enrolled = await world.NodeSummaryAsync();
        enrolled.GetProperty("freshness").GetString().Should().Be("LastSeen");
        enrolled.GetProperty("observations").GetArrayLength().Should().Be(0);

        // Reading needs a grant; with it the node answers and the product shows the value with source and age.
        var refused = await world.AgentPostAsync("readings", new { capabilityId = NodeCatalogue.Uptime, arguments = new Dictionary<string, string>() });
        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await world.GrantAsync(NodeCatalogue.Uptime);
        var accepted = await world.AgentPostAsync("readings", new { capabilityId = NodeCatalogue.Uptime, arguments = new Dictionary<string, string>() });
        accepted.StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await world.Poller.PollOnceAsync(CancellationToken.None)).Should().Be(new PollOutcome(true, 1));
        var summary = await world.NodeSummaryAsync();
        summary.GetProperty("freshness").GetString().Should().Be("Observed");
        var observation = summary.GetProperty("observations").EnumerateArray().Single();
        observation.GetProperty("capabilityId").GetString().Should().Be("uptime");
        observation.GetProperty("source").GetString().Should().Be("node:node-a/uptime");
        observation.GetProperty("ageSeconds").GetInt64().Should().BeGreaterThanOrEqualTo(0);

        // Restart without a grant: no proposal, no queued request, the node is not asked.
        var proposal = await world.AgentPostAsync("changes/proposals",
            new { capabilityId = NodeCatalogue.RestartService, arguments = new Dictionary<string, string> { ["unit"] = Unit } });
        proposal.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await world.RequestsAsync()).Should().ContainSingle(r => r.CapabilityId == NodeCatalogue.Uptime);
        world.Units.Restarted.Should().BeEmpty();

        // Granted and confirmed once: it runs once, reports the unit state, and cannot be queued again with the same confirmation.
        await world.GrantAsync(NodeCatalogue.RestartService);
        var confirmation = await world.ConfirmRestartAsync();
        (await world.RequestRestartAsync(confirmation)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await world.RequestRestartAsync(confirmation)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await world.Poller.PollOnceAsync(CancellationToken.None)).Should().Be(new PollOutcome(true, 1));
        (await world.Poller.PollOnceAsync(CancellationToken.None)).Should().Be(new PollOutcome(true, 0));

        world.Units.Restarted.Should().Equal(Unit);
        var restart = (await world.RequestsAsync()).Single(r => r.CapabilityId == NodeCatalogue.RestartService);
        restart.State.Should().Be(RequestState.Completed);
        restart.Outcome.Should().Be("Succeeded");
        restart.ConfirmationId.Should().Be(confirmation);
        await using var verify = world.Host.NewContext();
        (await verify.Observations.Where(o => o.CapabilityId == NodeCatalogue.RestartService).SingleAsync()).Status.Should().Be("Succeeded");
    }

    [Fact]
    public async Task An_outcome_the_node_cannot_confirm_is_unknown_and_is_not_retried()
    {
        await using var world = await World.StartAsync();
        await world.EnrolAsync();
        await world.GrantAsync(NodeCatalogue.RestartService);
        world.Units.State = null;
        var confirmation = await world.ConfirmRestartAsync();
        (await world.RequestRestartAsync(confirmation)).StatusCode.Should().Be(HttpStatusCode.Accepted);

        await world.Poller.PollOnceAsync(CancellationToken.None);
        world.Host.Time.Advance(TimeSpan.FromHours(1));
        await world.Poller.PollOnceAsync(CancellationToken.None);
        await world.Poller.PollOnceAsync(CancellationToken.None);

        world.Units.Restarted.Should().Equal(Unit);
        var request = (await world.RequestsAsync()).Single();
        request.State.Should().Be(RequestState.Completed);
        request.Outcome.Should().Be("Unknown");
        (await world.RequestRestartAsync(confirmation)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_silent_node_is_shown_as_unknown_with_the_time_of_its_last_observation()
    {
        await using var world = await World.StartAsync();
        await world.EnrolAsync();
        await world.GrantAsync(NodeCatalogue.Load);
        await world.AgentPostAsync("readings", new { capabilityId = NodeCatalogue.Load, arguments = new Dictionary<string, string>() });
        await world.Poller.PollOnceAsync(CancellationToken.None);
        var observedAt = world.Host.Time.GetUtcNow();

        world.Host.Time.Advance(TimeSpan.FromHours(2));
        var summary = await world.NodeSummaryAsync();

        summary.GetProperty("freshness").GetString().Should().Be("Unknown");
        summary.GetProperty("lastObservedAt").GetDateTimeOffset().Should().BeCloseTo(observedAt, TimeSpan.FromMilliseconds(1));
        summary.GetProperty("observations").EnumerateArray().Single().GetProperty("ageSeconds").GetInt64().Should().BeGreaterThanOrEqualTo(7200);
    }
}
