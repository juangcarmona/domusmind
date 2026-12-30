using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    [Fact]
    public async Task Cancelling_before_any_node_delivery_proves_no_process_started_and_leaves_no_claimable_work()
    {
        await using var world = await PreparationWorld.CreateAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        await world.ConfirmAsync(preview.Id, preview.SpecificationDigest);
        await world.CancelAsync(preview.Id);
        await world.CancelAsync(preview.Id);
        var turn = await world.ReadAsync(preview.Id);
        turn.Status.Should().Be("Cancelled");
        turn.ProcessStopped.Should().BeTrue();
        turn.ExecutionId.Should().BeNull();
        turn.Review.Should().BeNull();
        await using var operation = world.Operation();
        (await operation.Executions.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Preparation_preview_has_no_work_and_one_concrete_confirmation_queues_one_exact_root()
    {
        await using var world = await PreparationWorld.CreateAsync();
        var id = Guid.NewGuid();
        var first = await world.ProposeAsync(id);
        var replay = await world.ProposeAsync(id);
        replay.Should().BeEquivalentTo(first);
        first.Scope.RepositoryId.Should().Be(1176806574);
        first.Scope.AllowedPaths.Should().Equal("src/example.js", "src/new.js");
        first.Scope.WorkspaceBytes.Should().Be(8 * 1024 * 1024);
        first.Confirmed.Should().BeFalse();
        first.RootWorkId.Should().BeNull();
        await using (var platform = world.Platform()) (await platform.WorkItems.CountAsync()).Should().Be(0);
        var confirmed = await world.ConfirmAsync(id, first.SpecificationDigest);
        world.Clock.Advance(TimeSpan.FromHours(1));
        (await world.ConfirmAsync(id, first.SpecificationDigest)).Should().Be(confirmed, "replay returns identity without refreshing expired work");
        await using var verifyPlatform = world.Platform();
        var item = await verifyPlatform.WorkItems.SingleAsync();
        item.Id.Value.Should().Be(confirmed.RootWorkId);
        var budget = await verifyPlatform.WorkBudgets.SingleAsync();
        budget.ModelCallsLimit.Should().Be(first.Scope.ModelCallsLimit);
        budget.TokensLimit.Should().Be(first.Scope.TokensLimit);
        await using var verifyOperation = world.Operation();
        (await verifyOperation.RepositoryPreparations.SingleAsync()).Revision.Should().Be(1);
    }

    [Theory]
    [InlineData("source")]
    [InlineData("base")]
    [InlineData("policy")]
    [InlineData("runtime")]
    [InlineData("profile")]
    [InlineData("model")]
    [InlineData("budget")]
    [InlineData("grant")]
    [InlineData("owner")]
    [InlineData("shown-digest")]
    [InlineData("expired")]
    public async Task Changes_after_preview_refuse_confirmation_without_queuing_work(string change)
    {
        await using var world = await PreparationWorld.CreateAsync();
        var preview = await world.ProposeAsync(Guid.NewGuid());
        switch (change)
        {
            case "source": world.Metadata = world.Metadata with { SourceSha256 = new string('f', 64) }; break;
            case "base": world.Metadata = world.Metadata with { BaseRevision = new string('f', 40) }; break;
            case "policy": world.Policy = new string('f', 64); break;
            case "runtime": world.RuntimeHash = new string('a', 64); break;
            case "profile": world.Profiles.Value = world.Profiles.Value! with { Revision = Guid.NewGuid() }; break;
            case "model": world.Options.CurrentValue.RepositoryPreparationModel = "another-model"; break;
            case "budget": world.Profiles.Value = world.Profiles.Value! with { TokensLimit = 30000 }; break;
            case "owner": world.User.UserId = Guid.NewGuid(); break;
            case "expired": world.Clock.Advance(TimeSpan.FromMinutes(5)); break;
            case "grant":
                await using (var operation = world.Operation())
                {
                    (await operation.Grants.SingleAsync()).State = GrantState.Revoked;
                    await operation.SaveChangesAsync();
                }
                break;
        }
        await world.AdvertiseAsync();
        await world.Invoking(w => w.ConfirmAsync(preview.Id, change == "shown-digest" ? new string('f', 64) : preview.SpecificationDigest))
            .Should().ThrowAsync<OperationException>();
        await using var platform = world.Platform();
        (await platform.WorkItems.CountAsync()).Should().Be(0);
        (await platform.WorkBudgets.CountAsync()).Should().Be(0);
        await using var verify = world.Operation();
        (await verify.RepositoryPreparations.SingleAsync()).ConfirmedAt.Should().BeNull();
    }

    [Fact]
    public async Task Concurrent_concrete_confirmations_and_changed_question_replay_cannot_duplicate_work()
    {
        await using var world = await PreparationWorld.CreateAsync();
        var id = Guid.NewGuid();
        var preview = await world.ProposeAsync(id);
        await world.Invoking(w => w.ProposeAsync(id, "A different private instruction")).Should().ThrowAsync<OperationException>();
        var confirmations = await Task.WhenAll(world.ConfirmAsync(id, preview.SpecificationDigest), world.ConfirmAsync(id, preview.SpecificationDigest));
        confirmations[0].Should().Be(confirmations[1]);
        await using var platform = world.Platform();
        (await platform.WorkItems.CountAsync()).Should().Be(1);
        (await platform.WorkBudgets.CountAsync()).Should().Be(1);
        await using var operation = world.Operation();
        (await operation.RepositoryPreparations.SingleAsync()).Revision.Should().Be(1);
    }
}
