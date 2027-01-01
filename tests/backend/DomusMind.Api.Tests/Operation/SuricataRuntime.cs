using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host;
using DomusMind.Api.Tests.Languages;
using DomusMind.Api.Tests.ModelGateway;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Hosting;
using NodeExecutionConfiguration = DomusMind.Node.Identity.NodeExecutionConfiguration;
using DomusMind.Node.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Isolated core/agents stores, the actual agents host, and the node entry point reading this Linux host over mTLS.
/// The operator web session is a stand-in. This fixture does not install a resident node or qualify OS confinement.</summary>
internal sealed partial class SuricataRuntime : IAsyncDisposable
{
    public const string Route = "/api/operator-agents/suricata";
    private readonly string agentDatabase = $"suricata_agents_{Guid.NewGuid():N}";
    private readonly CancellationTokenSource stop = new();
    private readonly string nodeName = $"node-657-{Guid.NewGuid():N}"[..20];
    private string? admin;
    private WebApplication? agents;
    private NodeEndpointHost? wire;
    private NodeFiles? files;
    private X509Certificate2? certificate;
    private Task<int>? node;
    private NodeExecutionConfiguration? execution;
    private string? nodeBinary;
    private Task? firstOrdinaryPoll;
    private readonly StringWriter nodeErrors = new();
    public AgentApiHost Core { get; private set; } = null!;
    public Guid NodeId { get; private set; }
    public string NodeName => nodeName;
    public DateTimeOffset StartedAt { get; } = DateTimeOffset.UtcNow;
    public Guid Revision { get; } = Guid.NewGuid();
    public Guid IsolatedRevision { get; } = Guid.NewGuid();
    public Guid RepositoryRevision { get; } = Guid.NewGuid();
    public Guid ApplicationRevision { get; } = Guid.NewGuid();
    private bool PreparationEnabled => execution?.RepositoryPolicyPath is not null;
    private bool ApplicationEnabled => execution?.ApplicationPolicyPath is not null;

    public static async Task<SuricataRuntime> StartAsync(AgentApiDatabase database, EndpointSetting endpoint, HttpMessageHandler upstream,
        NodeExecutionConfiguration? execution = null, string? nodeBinary = null, Task? firstOrdinaryPoll = null)
    {
        var runtime = new SuricataRuntime { execution = execution, nodeBinary = nodeBinary, firstOrdinaryPoll = firstOrdinaryPoll };
        try { await runtime.StartCoreAsync(database, endpoint, upstream); return runtime; }
        catch { await runtime.DisposeAsync(); throw; }
    }

    private async Task StartCoreAsync(AgentApiDatabase database, EndpointSetting endpoint, HttpMessageHandler upstream)
    {
        await using (var events = new DomusMind.Infrastructure.Persistence.DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMind.Infrastructure.Persistence.DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options))
            await events.Database.EnsureCreatedAsync();
        admin = await PostgreSqlServer.AdminConnectionStringAsync();
        await SqlAsync($"CREATE DATABASE \"{agentDatabase}\"");
        var settings = EndpointSetting.Section([endpoint], "00:01:20");
        settings["Platform:Suricata:OwnerAccountId"] = AgentApiHost.Operator.ToString();
        settings["Platform:Suricata:Revision"] = Revision.ToString();
        if (execution is not null) settings["Platform:Suricata:IsolatedRevision"] = IsolatedRevision.ToString();
        if (PreparationEnabled) settings["Platform:Suricata:RepositoryRevision"] = RepositoryRevision.ToString();
        if (ApplicationEnabled) settings["Platform:Suricata:ApplicationRevision"] = ApplicationRevision.ToString();
        settings["Platform:Queue:RequestDeadline"] = "00:03:00";
        settings["Agents:Budget:ModelCalls"] = PreparationEnabled ? "12" : "4";
        settings["Agents:Budget:Tokens"] = execution is null ? "8000" : "32000";
        settings["Agents:Budget:Children"] = "0";
        var operation = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
            ["ConnectionStrings:domusmind"] = database.ConnectionString,
            ["Operation:IsolatedDiagnosisEnabled"] = (execution is not null).ToString(),
            ["Operation:RepositoryPreparationEnabled"] = PreparationEnabled.ToString(),
            ["Operation:RepositoryApplicationEnabled"] = ApplicationEnabled.ToString(),
            ["Operation:RepositoryPreparationModel"] = PreparationEnabled ? endpoint.Models.Single() : "",
            ["Operation:IsolatedDiagnosisModel"] = execution is null ? "" : endpoint.Models.Single() }).Build();
        Core = await AgentApiHost.StartAsync(database, gateway: true, settings: settings, environment: "Development",
            configureServices: services => {
                services.AddSingleton<IHomeMembers, NoHouseholdReads>();
                services.AddOperationModule(operation);
                services.AddOperationPersistence(operation);
                ConfigurePreparationEvents(services, database.ConnectionString);
                services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => upstream));
            }, configureApp: async app => {
                app.MapOperationEndpoints();
                await OperationModule.MigrateOperationAsync(app.Services, CancellationToken.None);
            });
        // Both HTTP faces use the same store and real work authority; only the node face listens on loopback TCP.
        wire = await NodeEndpointHost.StartAsync(postgresConnectionString: database.ConnectionString,
            authority: new CoreAuthority(Core.Services), clock: TimeProvider.System,
            configure: services => { ConfigureNodeExecution(services, endpoint.Models.Single()); ConfigurePreparationEvents(services, database.ConnectionString); },
            configureApp: ConfigureOrdinaryPollTiming);
        string enrolment;
        await using (var scope = Core.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            NodeId = (await new RegisterNode.Handler(db, TimeProvider.System).Handle(new(nodeName), CancellationToken.None)).NodeId;
            enrolment = (await new CreateEnrolmentToken.Handler(db, TimeProvider.System,
                Microsoft.Extensions.Options.Options.Create(new OperationOptions())).Handle(new(NodeId), CancellationToken.None)).Token;
            var capabilities = execution is null ? OperatorNodeWork.Readings : OperatorNodeWork.Readings.Append(DomusMind.Node.Protocol.NodeExecutionProtocol.Profile);
            if (PreparationEnabled) capabilities = capabilities.Append(DomusMind.Node.Protocol.RepositoryPreparationProtocol.Profile);
            if (ApplicationEnabled) capabilities = capabilities.Append(DomusMind.Node.Protocol.RepositoryApplicationProtocol.Profile);
            foreach (var capability in capabilities)
                await new GrantCapability.Handler(db, TimeProvider.System).Handle(new(NodeId, capability,
                    (await db.Capabilities.SingleAsync(c => c.Id == capability)).DefinitionHash, "isolated-runtime"), CancellationToken.None);
        }
        Core.Services.GetRequiredService<IConfiguration>()["Platform:Suricata:NodeId"] = NodeId.ToString();
        certificate = wire.Ca.IssueClient(nodeName);
        files = new NodeFiles(wire.Ca.Certificate, certificate, wire.NodeBase.ToString(),
            """{"version":"657-readonly","readings":[{"id":"memory"},{"id":"load"},{"id":"uptime"}],"actions":[]}""", nodeName);
        if (execution is not null)
            File.WriteAllText(files.ConfigPath, JsonSerializer.Serialize(files.Config with { Execution = execution }, JsonSerializerOptions.Web));
        if (await NodeHost.RunAsync(["enrol", files.ConfigPath, enrolment], TextWriter.Null, nodeErrors, stop.Token) != 0)
            throw new InvalidOperationException("The isolated node could not enroll: " + nodeErrors);
        node = RunNodeAsync();
        agents = AgentsHostApp.Create([], builder => {
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> {
                ["Core:BaseUrl"] = "http://suricata-core.test", ["Core:ClientId"] = AgentApiHost.ClientId,
                ["Core:ClientSecret"] = AgentApiHost.ClientSecret,
                ["ConnectionStrings:agents"] = new NpgsqlConnectionStringBuilder(admin) { Database = agentDatabase }.ConnectionString,
                ["Agents:Model"] = endpoint.Models.Single(), ["Agents:HeartbeatInterval"] = "00:00:01",
                ["Agents:ClaimWait"] = "00:00:01", ["Agents:RetryDelay"] = "00:00:00.100",
                ["Agents:SpecialistPollInterval"] = "00:00:00.100",
                ["Agents:SkillsRoot"] = Path.Combine(AppContext.BaseDirectory, "skills")
            });
            builder.Logging.ClearProviders();
            builder.Services.ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(Core.CreateHandler));
        });
        await agents.StartAsync();
    }

    public async Task<OperatorQuestionView> AskAsync(string question, CancellationToken ct)
    {
        using var submitted = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Post, Route + "/requests", AgentApiHost.Operator,
            new NewOperatorQuestion(question, Guid.NewGuid(), Revision)), ct);
        submitted.EnsureSuccessStatusCode();
        var id = (await submitted.Content.ReadFromJsonAsync<OperatorQuestionAccepted>(ct))!.Id;
        while (true)
        {
            using var response = await Core.Client.SendAsync(Core.AsMember(HttpMethod.Get, $"{Route}/requests/{id}", AgentApiHost.Operator), ct);
            response.EnsureSuccessStatusCode();
            var turn = (await response.Content.ReadFromJsonAsync<OperatorQuestionView>(ct))!;
            if (turn.Status is "completed" or "failed" or "expired" or "cancelled") return turn;
            if (node!.IsCompleted) throw new InvalidOperationException("The node loop stopped: " + nodeErrors);
            await Task.Delay(100, ct);
        }
    }

    public async Task<RuntimeEvidence> EvidenceAsync(Guid work, CancellationToken ct)
    {
        await using var scope = Core.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var requests = await db.Requests.AsNoTracking().Where(q => q.NodeId == NodeId).OrderBy(q => q.CapabilityId).ToListAsync(ct);
        var readings = await db.Observations.AsNoTracking().Where(o => o.NodeId == NodeId).OrderBy(o => o.CapabilityId)
            .Select(o => new Reading(o.CapabilityId, o.Status, o.Source, o.ObservedAt, o.PolicyVersion, o.ValueJson)).ToListAsync(ct);
        // Audit provenance is read from the core's store, never from the generated answer.
        var coreConnection = Core.Services.GetRequiredService<IConfiguration>().GetConnectionString("domusmind")!;
        await using var coreStore = new NpgsqlConnection(coreConnection);
        await coreStore.OpenAsync(ct);
        await using var call = new NpgsqlCommand("SELECT count(*), coalesce(bool_or(is_stub), false) FROM models.model_calls WHERE item_id = @work", coreStore);
        call.Parameters.AddWithValue("work", work);
        await using var row = await call.ExecuteReaderAsync(ct);
        await row.ReadAsync(ct);
        return new(requests.Count, requests.All(q => OperatorNodeWork.Readings.Contains(q.CapabilityId)),
            row.GetInt64(0), row.GetBoolean(1), readings);
    }

    internal sealed record Reading(string Capability, string Status, string Source, DateTimeOffset ObservedAt, string PolicyVersion, string Values);
    internal sealed record RuntimeEvidence(int Requests, bool ReadOnly, long ModelCalls, bool Stub, IReadOnlyList<Reading> Readings);

    private async Task SqlAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        if (agents is not null) { await agents.StopAsync(); await agents.DisposeAsync(); }
        if (node is not null) await node.WaitAsync(TimeSpan.FromSeconds(40));
        if (wire is not null) await wire.DisposeAsync();
        if (Core is not null) await Core.DisposeAsync();
        files?.Dispose();
        certificate?.Dispose();
        if (admin is not null) PostgreSqlServer.ClearPool(new NpgsqlConnectionStringBuilder(admin) { Database = agentDatabase }.ConnectionString);
        if (admin is not null) await SqlAsync($"DROP DATABASE IF EXISTS \"{agentDatabase}\" WITH (FORCE)");
        stop.Dispose();
        nodeErrors.Dispose();
    }

    private sealed class CoreAuthority(IServiceProvider core) : IAgentAuthority
    {
        public async Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken ct)
        {
            await using var scope = core.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<IAgentAuthority>().DeriveAsync(subject, ct);
        }
    }
    private sealed class NoHouseholdReads : IHomeMembers
    {
        public Task<HomeMember?> FindLinkedAsync(Guid familyId, Guid userId, CancellationToken ct) =>
            throw new InvalidOperationException("Operator diagnosis must not reach household membership.");
    }

}
