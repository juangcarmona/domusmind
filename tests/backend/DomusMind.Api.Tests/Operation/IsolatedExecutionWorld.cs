using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class IsolatedExecutionTests
{
    private sealed class Authority : IAgentAuthority, IWorkLeases
    {
        public bool Current { get; set; } = true;
        public Dictionary<Guid, AgentPrincipal> Principals { get; } = [];
        public Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken ct) => Task.FromResult(
            Current && subject is not null && Principals.TryGetValue(subject.ItemId, out var principal) && principal.Generation == subject.Generation
                ? AgentDerivation.Allowed(principal) : AgentDerivation.Refused(AgentRefusal.Forbidden));
        public Task<bool> IsCurrentAsync(Guid id, int generation, CancellationToken ct) =>
            Task.FromResult(Current && Principals.TryGetValue(id, out var p) && p.Generation == generation);
    }

    private sealed class World : IAsyncDisposable
    {
        public OperationFixture Fixture { get; }
        public Guid NodeId { get; private set; }
        public Authority Authority { get; } = new();
        public OperatorNodeExecutionAccess Access { get; }
        private readonly ServiceProvider options;

        private World(OperationFixture fixture)
        {
            Fixture = fixture;
            options = new ServiceCollection().Configure<OperationOptions>(o =>
            {
                o.IsolatedDiagnosisEnabled = true;
                o.IsolatedDiagnosisModel = "model-a";
            }).BuildServiceProvider();
            Access = new(fixture.Db, new(fixture.Db), options.GetRequiredService<IOptionsMonitor<OperationOptions>>(), fixture.Time);
        }

        public static async Task<World> CreateAsync(bool ready = true)
        {
            var world = new World(await OperationFixture.CreateAsync());
            world.NodeId = await world.Fixture.EnrolledAsync();
            foreach (var capability in OperatorNodeWork.Readings.Append(NodeExecutionProtocol.Profile))
                await world.Fixture.GrantAsync(world.NodeId, capability);
            if (ready) await world.AdvertiseAsync();
            return world;
        }

        public Task<Done> AdvertiseAsync(string version = NodeExecutionProtocol.EngineVersion) =>
            new ReportExecutionAvailability.Handler(Fixture.Db, Fixture.Time).Handle(new(NodeId,
                new(1, NodeExecutionProtocol.Profile, version, NodeExecutionProtocol.EngineSha256, new string('a', 64), true)), CancellationToken.None);

        public AgentPrincipal Actor()
        {
            var id = Guid.NewGuid();
            var owner = Guid.NewGuid();
            IReadOnlySet<string> tools = new HashSet<string>([IsolatedNodeWork.Tool]);
            var actor = new AgentPrincipal(id, 1, id, OperatorNodeWork.Agent, owner, new(id, owner, tools), tools,
                IsolatedNodeWork.Kind, NodeId, Fixture.Time.GetUtcNow().AddSeconds(90), "Why is this node slow? Preserve its original numeric units.");
            Authority.Principals[id] = actor;
            return actor;
        }

        public Task<IsolatedNodeDiagnosisResponse> RequestAsync(AgentPrincipal actor) => new RequestIsolatedDiagnosis.Handler(
            Fixture.Db, Access, Authority, Authority, Fixture.Time).Handle(new(actor), CancellationToken.None);
        public Task<NodeExecutionDelivery> ClaimAsync(int version = 1) => new ClaimNodeExecution.Handler(
            Fixture.Db, Access, Authority, Authority, Fixture.Time).Handle(new(NodeId,
                new(version, NodeExecutionProtocol.Profile, NodeExecutionProtocol.EngineVersion)), CancellationToken.None);
        public Task<NodeExecutionContinuation> RenewAsync(Guid id, long generation = 1) => new RenewNodeExecution.Handler(
            Fixture.Db, Access, Authority, Authority, Fixture.Time).Handle(new(NodeId, id, new(generation, 0)), CancellationToken.None);
        public Task<NodeExecutionAcknowledgement> EventAsync(Guid id, long sequence, string state, bool stopped = false) =>
            new ReportExecutionEvent.Handler(Fixture.Db, Access, Authority, Authority, Fixture.Time).Handle(
                new(NodeId, id, new(sequence, 1, state, stopped, Fixture.Time.GetUtcNow())), CancellationToken.None);
        public Task<Done> ArtifactAsync(Guid id, NodeResult[] evidence) => new StoreExecutionArtifact.Handler(
            Fixture.Db, Access, Authority, Authority, Fixture.Time).Handle(new(NodeId, id, new(1, evidence, "Synthetic diagnosis.")), CancellationToken.None);

        public NodeResult[] Evidence(Guid id) => OperatorNodeWork.Readings.Select(capability =>
        {
            var key = $"{id:N}:{capability}";
            Dictionary<string, string> values = capability switch
            {
                "memory" => new() { ["totalBytes"] = "1000", ["availableBytes"] = "500" },
                "load" => new() { ["load1"] = "0.1", ["load5"] = "0.2", ["load15"] = "0.3" },
                _ => new() { ["uptimeSeconds"] = "123.5" }
            };
            return new NodeResult(key, key, NodeResultStatus.Succeeded, null, values, $"node:node-a/{capability}",
                Fixture.Time.GetUtcNow(), new("read-only-fixture", new string('b', 64)));
        }).ToArray();

        public async ValueTask DisposeAsync()
        {
            await Fixture.DisposeAsync();
            await options.DisposeAsync();
        }
    }
}
