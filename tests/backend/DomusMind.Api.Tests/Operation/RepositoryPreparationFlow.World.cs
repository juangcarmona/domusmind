using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Skills;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    /// <summary>Actual handlers, stores and event/queue transaction; authenticated owner and configured tuple are declared stand-ins.</summary>
    private sealed partial class PreparationWorld : IAsyncDisposable
    {
        private readonly TestDatabase database;
        private readonly ServiceProvider options = new ServiceCollection().Configure<OperationOptions>(o =>
        { o.RepositoryPreparationEnabled = true; o.RepositoryPreparationModel = "local-preparation-test-model"; }).BuildServiceProvider();
        internal readonly FakeTime Clock = new(new(2026, 12, 30, 11, 0, 0, TimeSpan.Zero));
        internal readonly PreparationUser User = new(Guid.NewGuid());
        internal readonly PreparationProfiles Profiles = new();
        internal IOptionsMonitor<OperationOptions> Options => options.GetRequiredService<IOptionsMonitor<OperationOptions>>();
        internal RepositoryWorkspaceMetadata Metadata = new(1, Guid.NewGuid(), "juangcarmona/domusmind", 1176806574,
            new string('a', 40), new string('b', 64), "node-test-v1", new string('c', 64), ["src/example.js", "src/new.js"],
            [new("src/example.js", new string('d', 64))]);
        internal string Policy = new('e', 64);
        internal string RuntimeHash = new('f', 64);
        private PreparationWorld(TestDatabase database) => this.database = database;
        private DomusMindDbContext Core() => new(new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
        internal OperationDbContext Operation() => database.Context();
        internal PlatformDbContext Platform() => new(PlatformPersistence.Options(database.ConnectionString));

        internal static async Task<PreparationWorld> CreateAsync()
        {
            var world = new PreparationWorld(await TestDatabase.CreateAsync());
            await using var core = world.Core();
            await using var operation = world.Operation();
            await using var platform = world.Platform();
            await core.Database.EnsureCreatedAsync();
            await operation.Database.MigrateAsync();
            await platform.Database.MigrateAsync();
            await CapabilitySeeder.SeedAsync(operation, default);
            var nodeId = Guid.NewGuid();
            world.Profiles.Value = new(world.User.UserId!.Value, nodeId, Guid.NewGuid(), 12, 20000);
            operation.Nodes.Add(new OperationNode { Id = nodeId, Name = "preparation-node", State = NodeState.Enabled, CreatedAt = world.Clock.GetUtcNow() });
            var capability = await operation.Capabilities.SingleAsync(c => c.Id == RepositoryPreparationProtocol.Profile);
            operation.Grants.Add(new NodeGrant { Id = Guid.NewGuid(), NodeId = nodeId, CapabilityId = capability.Id,
                ReviewedDefinitionHash = capability.DefinitionHash, ReviewedBy = "synthetic operator", ReviewedAt = world.Clock.GetUtcNow(), State = GrantState.Granted });
            await operation.SaveChangesAsync();
            await world.AdvertiseAsync();
            return world;
        }

        internal async Task AdvertiseAsync()
        {
            await using var operation = Operation();
            await new ReportRepositoryAvailability.Handler(operation, Clock).Handle(new(Profiles.Value!.NodeId,
                new(1, true, RepositoryPreparationProtocol.Profile, NodeExecutionProtocol.EngineVersion,
                    NodeExecutionProtocol.EngineSha256, Policy, Metadata, RuntimeHash)), default);
        }

        internal async Task<RepositoryPreparationPreview> ProposeAsync(Guid id, string question = "Prepare a private source change")
        {
            await using var scope = new PreparationScope(this);
            return await new ProposeRepositoryPreparation.Handler(User, Profiles, scope.Access, scope.Operation, scope.Mutations, scope.Events, Clock)
                .Handle(new(new(id, Profiles.Value!.Revision, question)), default);
        }

        internal async Task<RepositoryPreparationAccepted> ConfirmAsync(Guid id, string digest)
        {
            await using var scope = new PreparationScope(this);
            return await new DomusMind.Modules.Operation.ConfirmRepositoryPreparation.Handler(User, Profiles, scope.Access,
                scope.Operation, scope.Mutations, scope.Events, Clock).Handle(new(id, digest), default);
        }

        internal async Task<AgentPrincipal> ClaimAsync()
        {
            await using var scope = new PreparationScope(this);
            var lease = await scope.Queue.ClaimAsync("preparation-test-host", default) ?? throw new InvalidOperationException("No work queued.");
            return (await scope.Authority.DeriveAsync(new(lease.Id.Value, lease.Generation), default)).Principal
                ?? throw new InvalidOperationException("Confirmed work was not admitted.");
        }

        internal async Task<AgentDerivation> DeriveAsync(AgentPrincipal principal)
        {
            await using var scope = new PreparationScope(this);
            return await scope.Authority.DeriveAsync(new(principal.ItemId, principal.Generation), default);
        }

        internal async Task<RepositoryPreparationProgress> RequestAsync(AgentPrincipal principal)
        {
            await using var scope = new PreparationScope(this);
            return await new RequestRepositoryPreparation.Handler(scope.Operation, scope.Access, scope.Leases,
                scope.Authority, scope.PreparationAuthority, Clock).Handle(new(principal), default);
        }

        internal async Task<RepositoryPreparationOffer?> ClaimNodeAsync()
        {
            await using var scope = new PreparationScope(this);
            var diagnoses = new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock);
            return (await new ClaimRepositoryPreparation.Handler(scope.Operation, scope.Access, diagnoses, scope.Authority, scope.Leases, Clock)
                .Handle(new(Profiles.Value!.NodeId, new(1, RepositoryPreparationProtocol.Profile, NodeExecutionProtocol.EngineVersion)), default)).Offer;
        }

        internal async Task CaptureAsync(Guid id, RepositoryArtifactUpload upload)
        {
            await using var scope = new PreparationScope(this);
            await new StorePreparationArtifact.Handler(scope.Operation, scope.Mutations, scope.Events, Clock)
                .Handle(new(Profiles.Value!.NodeId, id, upload), default);
        }

        internal async Task<bool> AttachAsync(Guid id, long generation, string hash)
        {
            await using var scope = new PreparationScope(this);
            return await new AttachPreparationReceipt.Handler(scope.Operation, scope.Authority, scope.Leases,
                new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock), Clock).Handle(new(Profiles.Value!.NodeId, id, generation, hash), default);
        }

        internal async Task CancelAsync(Guid id)
        {
            await using var scope = new PreparationScope(this);
            var work = new RepositoryPreparationWorkAccess(scope.Queue);
            (await new CancelRepositoryPreparation.Handler(User, Profiles, scope.Queue, work, new ConfirmedRepositoryPreparations(scope.Operation))
                .Handle(new(id), default)).Value.Should().BeTrue();
        }

        internal async Task<RepositoryPreparationRequestView> ReadAsync(Guid id)
        {
            await using var scope = new PreparationScope(this);
            return await new ReadRepositoryPreparation.Handler(User, Profiles, scope.Access, scope.Operation,
                new RepositoryPreparationWorkAccess(scope.Queue),
                new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock), Clock)
                .Handle(new(id), default);
        }

        public async ValueTask DisposeAsync() { await options.DisposeAsync(); await database.DisposeAsync(); }

        private sealed partial class PreparationScope : IAsyncDisposable
        {
            private readonly DomusMindDbContext core;
            private readonly PlatformDbContext platform;
            private readonly ServiceProvider services;
            internal readonly OperationDbContext Operation;
            internal readonly OperatorRepositoryAccess Access;
            internal readonly RepositoryMutation Mutations;
            internal readonly EventLogWriter Events;
            internal readonly WorkQueue Queue;
            internal readonly AgentAuthority Authority;
            internal readonly WorkLeases Leases;
            internal readonly RepositoryPreparationAuthority PreparationAuthority;
            internal PreparationScope(PreparationWorld world)
            {
                core = world.Core(); Operation = world.Operation(); platform = world.Platform();
                Access = new(Operation, world.Options, world.Clock);
                Mutations = new(Operation, new DomusMind.Infrastructure.Operation.RepositoryEventTransactions(core));
                Queue = new WorkQueue(platform, world.Clock, Microsoft.Extensions.Options.Options.Create(new WorkQueueOptions()),
                    Microsoft.Extensions.Options.Options.Create(new AgentBudgetOptions()));
                PreparationAuthority = new(Operation, world.Profiles, Access, new ConfirmedRepositoryPreparations(Operation));
                InitializeApplication(world);
                var admission = new OperatorNodeAdmission(new PreparationOperators(world.Profiles.Value!.OwnerAccountId),
                    world.options.GetRequiredService<IOptionsMonitor<OperatorNodeOptions>>(), Queue, world.Clock,
                    repositoryProfile: world.Profiles, repositoryAuthority: PreparationAuthority,
                    applicationProfile: world.ApplicationProfiles, applicationAuthority: ApplicationAuthority);
                Authority = new(Queue, world.Clock, new NoPreparationFamilyGrants(), operatorNodes: admission);
                Leases = new(Queue, world.Clock);
                services = new ServiceCollection().AddSingleton<IDomainEventHandler<DomusMind.Domain.Operation.Events.RepositoryPreparationConfirmed>>(
                    new EnqueueRepositoryPreparation(Queue, new ConfirmedRepositoryPreparations(Operation)))
                    .AddSingleton<IDomainEventHandler<DomusMind.Domain.Operation.Events.RepositoryApplicationConfirmed>>(
                        new EnqueueRepositoryApplication(Queue, new ConfirmedRepositoryApplications(Operation))).BuildServiceProvider();
                Events = new(core, new DomainEventDispatcher(services),
                    [new OperationEventCommitParticipant(Operation), new PreparationQueueCommitParticipant(platform)]);
            }
            public async ValueTask DisposeAsync()
            {
                await services.DisposeAsync(); await platform.DisposeAsync(); await Operation.DisposeAsync(); await core.DisposeAsync();
            }
        }
    }

    private sealed class PreparationProfiles : IRepositoryOperatorProfile
    {
        internal RepositoryOperatorProfile? Value;
        public RepositoryOperatorProfile? Current(Guid owner) => Value is { } p && p.OwnerAccountId == owner ? p : null;
    }
    private sealed class PreparationOperators(Guid owner) : IPlatformOperators
    {
        public bool IsOperator(Guid userId) => userId == owner;
    }
    private sealed class NoPreparationFamilyGrants : IAgentGrants
    {
        public Task<RequestGrant?> GrantForAsync(Guid rootId, Guid member, CancellationToken ct) =>
            throw new InvalidOperationException("Operator preparation cannot read a family grant.");
    }
    private sealed class PreparationUser(Guid id) : ICurrentUser
    {
        public Guid? UserId { get; set; } = id;
        public string? Email => null;
        public bool IsAuthenticated => UserId is not null;
        public IReadOnlyCollection<string> Roles => ["operator"];
    }
}
