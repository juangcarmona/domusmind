using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Fact]
    public async Task Execution_history_and_unknown_state_survive_database_reload_without_another_claim()
    {
        await using var database = await TestDatabase.CreateAsync();
        var nodeId = Guid.NewGuid();
        var executionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var sourceTime = now.AddTicks(7);
        const string evidence = """[{"source":"node:execution-node/uptime","seconds":"321"}]""";
        await using (var db = database.Context())
        {
            await db.Database.MigrateAsync();
            db.Nodes.Add(new OperationNode { Id = nodeId, Name = "execution-node", State = NodeState.Enabled, CreatedAt = now });
            var execution = NewExecution(executionId, nodeId, now);
            db.Executions.Add(execution);
            execution.Claim(now, TimeSpan.FromSeconds(15)).Should().BeTrue();
            execution.Record(1, 1, ExecutionState.Running, false, sourceTime, now).Should().BeTrue();
            execution.AttachArtifact(1, evidence, "Synthetic diagnosis", now).Should().BeTrue();
            await db.SaveChangesAsync();
        }

        await using (var db = database.Context())
        {
            var execution = await db.Executions.Include(e => e.Progress).SingleAsync(e => e.Id == executionId);
            execution.Progress.Should().ContainSingle();
            execution.LastSequence.Should().Be(1);
            execution.Record(1, 1, ExecutionState.Running, false, sourceTime, now).Should().BeTrue();
            execution.EvidenceJson.Should().Be(evidence);
            execution.AttachArtifact(1, evidence, "Synthetic diagnosis", now).Should().BeTrue();
            execution.Expire(now.AddSeconds(15));
            execution.Claim(now.AddSeconds(15), TimeSpan.FromSeconds(15)).Should().BeFalse();
            execution.State.Should().Be(ExecutionState.Unknown);
            await db.SaveChangesAsync();
        }

        await using var reloaded = database.Context();
        var saved = await reloaded.Executions.Include(e => e.Progress).SingleAsync(e => e.Id == executionId);
        saved.State.Should().Be(ExecutionState.Unknown);
        saved.Progress.Should().ContainSingle().Which.State.Should().Be(ExecutionState.Running);
        saved.StopRequested.Should().BeTrue();
    }

    [Fact]
    public async Task The_database_fences_racing_claims_and_duplicate_logical_executions()
    {
        await using var database = await TestDatabase.CreateAsync();
        var nodeId = Guid.NewGuid();
        var executionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using (var setup = database.Context())
        {
            await setup.Database.MigrateAsync();
            setup.Nodes.Add(new OperationNode { Id = nodeId, Name = "execution-node", State = NodeState.Enabled, CreatedAt = now });
            setup.Executions.Add(NewExecution(executionId, nodeId, now));
            await setup.SaveChangesAsync();
        }

        await using var first = database.Context();
        await using var second = database.Context();
        var a = await first.Executions.SingleAsync(e => e.Id == executionId);
        var b = await second.Executions.SingleAsync(e => e.Id == executionId);
        a.Claim(now, TimeSpan.FromSeconds(15)).Should().BeTrue();
        b.Claim(now, TimeSpan.FromSeconds(15)).Should().BeTrue();
        await first.SaveChangesAsync();
        await second.Invoking(db => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateConcurrencyException>();

        await using var duplicate = database.Context();
        var sameRoot = NewExecution(Guid.NewGuid(), nodeId, now);
        sameRoot.RootWorkId = a.RootWorkId;
        duplicate.Executions.Add(sameRoot);
        await duplicate.Invoking(db => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>();
    }

    private static NodeExecution NewExecution(Guid id, Guid nodeId, DateTimeOffset now) => new()
    {
        Id = id, RootWorkId = Guid.NewGuid(), RootGeneration = 1, OwnerId = Guid.NewGuid(),
        TargetNodeId = nodeId, ExecutorNodeId = nodeId, ProfileId = "suricata-evidence-v1",
        EngineVersion = "2.1.0", SpecificationDigest = new string('a', 64),
        Instruction = "Diagnose this synthetic reading bundle.", CreatedAt = now, NotAfter = now.AddMinutes(2)
    };
}
