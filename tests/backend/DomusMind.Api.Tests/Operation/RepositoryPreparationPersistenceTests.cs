using DomusMind.Domain.Operation.Events;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Preparation_confirmation_event_and_exact_work_commit_or_roll_back_together(bool failReaction)
    {
        await using var database = await TestDatabase.CreateAsync();
        var coreOptions = new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options;
        var nodeId = Guid.NewGuid();
        var owner = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var preparation = new RepositoryPreparation(Guid.NewGuid(), Guid.NewGuid(), owner, nodeId, Guid.NewGuid(),
            new string('a', 64), new string('b', 64), "{\"question\":\"private repository instruction\"}", now, now.AddMinutes(5));
        await using (var core = new DomusMindDbContext(coreOptions)) await core.Database.EnsureCreatedAsync();
        await using (var operation = database.Context())
        await using (var platform = new PlatformDbContext(PlatformPersistence.Options(database.ConnectionString)))
        {
            await operation.Database.MigrateAsync();
            await platform.Database.MigrateAsync();
            operation.Nodes.Add(new OperationNode { Id = nodeId, Name = "preparation-node", State = NodeState.Enabled, CreatedAt = now });
            preparation.ClearDomainEvents(); // Seed the already-proposed preview; the test observes confirmation only.
            operation.RepositoryPreparations.Add(preparation);
            await operation.SaveChangesAsync();
        }
        await using (var core = new DomusMindDbContext(coreOptions))
        await using (var operation = database.Context())
        await using (var platform = new PlatformDbContext(PlatformPersistence.Options(database.ConnectionString)))
        {
            var stored = await operation.RepositoryPreparations.SingleAsync(p => p.Id == preparation.Id);
            stored.Confirm(owner, nodeId, stored.ProfileRevision, stored.SourceSha256, stored.SpecificationDigest, now.AddSeconds(1))
                .Should().Be(PreparationConfirmation.Confirmed);
            var queue = new WorkQueue(platform, TimeProvider.System, Options.Create(new WorkQueueOptions()), Options.Create(new AgentBudgetOptions()));
            var collection = new ServiceCollection().AddSingleton<IDomainEventHandler<RepositoryPreparationConfirmed>>(
                new EnqueueRepositoryPreparation(queue, new ConfirmedRepositoryPreparations(operation)));
            if (failReaction) collection.AddSingleton<IDomainEventHandler<RepositoryPreparationConfirmed>>(new FailedPreparationReaction());
            using var services = collection.BuildServiceProvider();
            var writer = new EventLogWriter(core, new DomainEventDispatcher(services),
                [new OperationEventCommitParticipant(operation), new PreparationQueueCommitParticipant(platform)]);
            if (failReaction)
                await writer.Invoking(w => w.WriteAsync([stored])).Should().ThrowAsync<InvalidOperationException>();
            else await writer.WriteAsync([stored]);
        }
        if (!failReaction)
        {
            await using var operation = database.Context();
            await using var platform = new PlatformDbContext(PlatformPersistence.Options(database.ConnectionString));
            var stored = await operation.RepositoryPreparations.SingleAsync(p => p.Id == preparation.Id);
            var queue = new WorkQueue(platform, TimeProvider.System, Options.Create(new WorkQueueOptions()), Options.Create(new AgentBudgetOptions()));
            // Replay uses a fresh receiver scope, as actual delivery does after the original transaction commits.
            await new EnqueueRepositoryPreparation(queue, new ConfirmedRepositoryPreparations(operation)).Handle(
                new(stored.Id, stored.RootWorkId, owner, nodeId, stored.ProfileRevision, stored.SpecificationDigest,
                    stored.WorkNotAfter!.Value, stored.ConfirmedAt!.Value.UtcDateTime), default);
            await queue.Invoking(q => q.EnqueueAsync(new(RepositoryPreparationWork.Kind, OperatorNodeWork.Agent, "{}",
                "repository-preparation:" + stored.Id.ToString("N"), stored.WorkNotAfter.Value, 1,
                Requester: owner, WorkId: Guid.NewGuid()), default)).Should().ThrowAsync<InvalidOperationException>();
        }
        await using var verifyOperation = database.Context();
        await using var verifyCore = new DomusMindDbContext(coreOptions);
        await using var verifyPlatform = new PlatformDbContext(PlatformPersistence.Options(database.ConnectionString));
        var saved = await verifyOperation.RepositoryPreparations.SingleAsync(p => p.Id == preparation.Id);
        if (failReaction)
        {
            saved.ConfirmedAt.Should().BeNull();
            saved.Revision.Should().Be(0);
            (await verifyCore.EventLog.CountAsync()).Should().Be(0);
            (await verifyPlatform.WorkItems.CountAsync()).Should().Be(0);
            (await verifyPlatform.WorkBudgets.CountAsync()).Should().Be(0);
        }
        else
        {
            saved.ConfirmedAt.Should().NotBeNull();
            saved.Revision.Should().Be(1);
            var logged = await verifyCore.EventLog.SingleAsync();
            logged.EventType.Should().Be(nameof(RepositoryPreparationConfirmed));
            logged.Module.Should().Be("Operation");
            logged.PayloadJson.Should().NotContain("private repository instruction");
            var work = await verifyPlatform.WorkItems.SingleAsync();
            work.Id.Value.Should().Be(preparation.RootWorkId);
            work.RootId.Should().Be(preparation.RootWorkId);
            work.Kind.Should().Be(RepositoryPreparationWork.Kind);
            work.Requester.Should().Be(owner);
            work.MaxAttempts.Should().Be(1);
            work.Routing.Should().Be(WorkRouting.LocalOnly);
            (await verifyPlatform.WorkBudgets.CountAsync()).Should().Be(1);
        }
    }

    [Fact]
    public async Task Racing_confirmations_are_fenced_by_the_persisted_preparation_revision()
    {
        await using var database = await TestDatabase.CreateAsync();
        var now = DateTimeOffset.UtcNow;
        var p = new RepositoryPreparation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('a', 64), new string('b', 64), "{\"question\":\"synthetic instruction\"}", now, now.AddMinutes(5));
        await using (var setup = database.Context())
        {
            await setup.Database.MigrateAsync();
            setup.Nodes.Add(new OperationNode { Id = p.NodeId, Name = "confirmation-node", State = NodeState.Enabled, CreatedAt = now });
            p.ClearDomainEvents();
            setup.RepositoryPreparations.Add(p);
            await setup.SaveChangesAsync();
        }
        await using var first = database.Context();
        await using var second = database.Context();
        var a = await first.RepositoryPreparations.SingleAsync();
        var b = await second.RepositoryPreparations.SingleAsync();
        foreach (var value in new[] { a, b })
            value.Confirm(value.OwnerAccountId, value.NodeId, value.ProfileRevision, value.SourceSha256, value.SpecificationDigest, now.AddSeconds(1))
                .Should().Be(PreparationConfirmation.Confirmed);
        await first.SaveChangesAsync();
        await second.Invoking(db => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    private sealed class FailedPreparationReaction : IDomainEventHandler<RepositoryPreparationConfirmed>
    {
        public Task Handle(RepositoryPreparationConfirmed e, CancellationToken ct) => Task.FromException(new InvalidOperationException("Synthetic queue reaction failure."));
    }
}
