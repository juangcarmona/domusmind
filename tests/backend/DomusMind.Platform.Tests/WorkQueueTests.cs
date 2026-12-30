using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Platform.Tests;

[Collection(PlatformCollection.Name)]
public sealed class WorkQueueTests(PlatformDatabase database)
{
    [Fact]
    public async Task Enqueue_stores_a_queued_item_and_repeats_of_the_idempotency_key_return_the_same_item()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);

        var first = await h.EnqueueAsync(key: "request-42");
        var second = await h.EnqueueAsync(key: "request-42");

        second.Should().Be(first);
        var item = await h.GetAsync(first);
        item!.Status.Should().Be(WorkStatus.Queued);
        item.Attempts.Should().Be(0);
        item.LeaseGeneration.Should().Be(0);
    }

    [Fact]
    public async Task Index_work_is_deduplicated_and_never_claimed_by_an_agent()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var target = new DomusMind.Modules.Platform.Contracts.KnowledgeIndexTarget(
            "documents", Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D"), Guid.Empty);
        await h.WithQueueAsync(async queue =>
        {
            var index = new KnowledgeIndexWork(queue, h.Fake!);
            await index.EnqueueAsync(target, default);
            await index.EnqueueAsync(target, default);
            return true;
        });

        (await h.ClaimAsync()).Should().BeNull();
        await h.WithQueueAsync(async queue =>
        {
            var index = new KnowledgeIndexWork(queue, h.Fake!);
            var claim = await index.ClaimAsync(TimeSpan.FromMinutes(2), default);
            claim.Should().NotBeNull();
            claim!.Target.Should().Be(target);
            (await index.ClaimAsync(TimeSpan.FromMinutes(2), default)).Should().BeNull();
            await index.CompleteAsync(claim!, default);
            return true;
        });
    }

    [Fact]
    public async Task Reading_progress_tracks_only_the_requested_index_revision_and_generation()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var target = new DomusMind.Modules.Platform.Contracts.KnowledgeIndexTarget(
            "documents", Guid.NewGuid().ToString("D"), Guid.NewGuid().ToString("D"), Guid.NewGuid());
        var previous = target with { Version = Guid.NewGuid().ToString("D") };
        var obsolete = target with { RebuildGeneration = Guid.NewGuid() };

        await h.WithQueueAsync(async queue =>
        {
            var index = new KnowledgeIndexWork(queue, h.Fake!);
            await index.EnqueueAsync(target, default);
            (await index.ReadProgressAsync([target, previous, obsolete], default)).Should().ContainSingle()
                .Which.Value.State.Should().Be("queued");
            var claim = (await index.ClaimAsync(TimeSpan.FromMinutes(2), default))!;
            (await index.ReadProgressAsync([target], default))[target].State.Should().Be("claimed");
            await index.FailAsync(claim, "embedding_unavailable", retryable: true, default);
            (await index.ReadProgressAsync([target], default))[target].Should().BeEquivalentTo(
                new { State = "queued", ErrorCode = "embedding_unavailable" });
            claim = (await index.ClaimAsync(TimeSpan.FromMinutes(2), default))!;
            await index.FailAsync(claim, "extraction_failed", retryable: false, default);
            (await index.ReadProgressAsync([target], default))[target].Should().BeEquivalentTo(
                new { State = "failed", ErrorCode = "extraction_failed" });
            return true;
        });
    }

    [Fact]
    public async Task Concurrent_claimers_get_distinct_items()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var ids = new List<DomusMind.Modules.Platform.Persistence.WorkItemId>();
        for (var i = 0; i < 12; i++) ids.Add(await h.EnqueueAsync());

        var claims = await Task.WhenAll(Enumerable.Range(0, 20).Select(n => h.ClaimAsync($"host-{n}")));

        var got = claims.Where(c => c is not null).Select(c => c!.Id).ToArray();
        got.Should().HaveCount(12, "there were twelve items and twenty claimers");
        got.Should().OnlyHaveUniqueItems();
        got.Should().BeEquivalentTo(ids);
        claims.Count(c => c is null).Should().Be(8);
        claims.Where(c => c is not null).Should().OnlyContain(c => c!.Generation == 1 && c.Attempt == 1);
    }

    [Fact]
    public async Task Claim_takes_the_oldest_queued_item_first()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var older = await h.EnqueueAsync();
        h.Fake!.Advance(TimeSpan.FromSeconds(1));
        await h.EnqueueAsync();

        (await h.ClaimAsync())!.Id.Should().Be(older);
    }

    [Fact]
    public async Task A_stale_generation_is_refused_after_the_item_was_claimed_again()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync();
        var first = (await h.ClaimAsync("host-1"))!;
        h.Fake!.Advance(h.Options.LeaseDuration + TimeSpan.FromSeconds(1));
        (await h.ReapAsync()).Requeued.Should().Be(1);
        var second = (await h.ClaimAsync("host-2"))!;

        second.Id.Should().Be(id);
        second.Generation.Should().Be(first.Generation + 1);
        (await h.WithQueueAsync(q => q.HeartbeatAsync(id, first.Generation, default))).Should().Be(LeaseResult.Stale);
        (await h.WithQueueAsync(q => q.CompleteAsync(id, first.Generation, """{"answer":"late"}""", default))).Should().Be(LeaseResult.Stale);
        (await h.WithQueueAsync(q => q.FailAsync(id, first.Generation, "model_unavailable", false, null, default))).Should().Be(LeaseResult.Stale);
        (await h.GetAsync(id))!.Status.Should().Be(WorkStatus.Claimed);
        (await h.WithQueueAsync(q => q.CompleteAsync(id, second.Generation, """{"answer":"on time"}""", default))).Should().Be(LeaseResult.Applied);
    }

    [Fact]
    public async Task Heartbeat_renews_the_lease_so_the_reaper_leaves_the_item_alone()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync();
        var lease = (await h.ClaimAsync())!;
        var half = h.Options.LeaseDuration * 0.7;

        h.Fake!.Advance(half);
        (await h.WithQueueAsync(q => q.HeartbeatAsync(id, lease.Generation, default))).Should().Be(LeaseResult.Applied);
        h.Fake.Advance(half);

        (await h.ReapAsync()).Should().Be(new ReapResult(0, 0, 0));
        (await h.GetAsync(id))!.Status.Should().Be(WorkStatus.Claimed);

        h.Fake.Advance(h.Options.LeaseDuration);
        (await h.ReapAsync()).Requeued.Should().Be(1);
    }

    [Fact]
    public async Task An_expired_lease_requeues_the_item_while_attempts_remain()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync(maxAttempts: 2);
        await h.ClaimAsync();
        h.Fake!.Advance(h.Options.LeaseDuration + TimeSpan.FromSeconds(1));

        (await h.ReapAsync()).Should().Be(new ReapResult(0, 1, 0));

        var item = (await h.GetAsync(id))!;
        item.Status.Should().Be(WorkStatus.Queued);
        item.Attempts.Should().Be(1);
        item.ClaimedBy.Should().BeNull();
        item.LeaseExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task An_expired_lease_fails_the_item_with_lease_lost_when_no_attempt_remains()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync(maxAttempts: 2);
        await h.ClaimAsync();
        h.Fake!.Advance(h.Options.LeaseDuration + TimeSpan.FromSeconds(1));
        await h.ReapAsync();
        await h.ClaimAsync();
        h.Fake.Advance(h.Options.LeaseDuration + TimeSpan.FromSeconds(1));

        (await h.ReapAsync()).Should().Be(new ReapResult(0, 0, 1));

        var item = (await h.GetAsync(id))!;
        item.Status.Should().Be(WorkStatus.Failed);
        item.OutcomeCode.Should().Be("lease_lost");
        item.Attempts.Should().Be(2);
    }

    [Fact]
    public async Task A_queued_item_past_its_deadline_expires_as_agents_unavailable_and_cannot_be_claimed()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync(deadlineIn: TimeSpan.FromSeconds(90));
        h.Fake!.Advance(TimeSpan.FromSeconds(91));

        (await h.ClaimAsync()).Should().BeNull("a claim never returns an item past its deadline");
        (await h.ReapAsync()).Expired.Should().Be(1);

        var item = (await h.GetAsync(id))!;
        item.Status.Should().Be(WorkStatus.Expired);
        item.OutcomeCode.Should().Be("agents_unavailable");
    }

    [Fact]
    public async Task A_claimed_item_past_its_deadline_expires_even_when_its_lease_is_alive()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync(deadlineIn: TimeSpan.FromSeconds(20));
        var lease = (await h.ClaimAsync())!;
        h.Fake!.Advance(TimeSpan.FromSeconds(21));

        (await h.ReapAsync()).Expired.Should().Be(1);

        (await h.GetAsync(id))!.Status.Should().Be(WorkStatus.Expired);
        (await h.WithQueueAsync(q => q.CompleteAsync(id, lease.Generation, "{}", default))).Should().Be(LeaseResult.Stale);
    }

    [Fact]
    public async Task Complete_is_idempotent_for_the_same_generation()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync();
        var lease = (await h.ClaimAsync())!;
        const string outcome = """{"answer":"Done","answeredBy":{"endpoint":"dev-stub","kind":"stub"}}""";

        (await h.WithQueueAsync(q => q.CompleteAsync(id, lease.Generation, outcome, default))).Should().Be(LeaseResult.Applied);
        (await h.WithQueueAsync(q => q.CompleteAsync(id, lease.Generation, outcome, default))).Should().Be(LeaseResult.AlreadyApplied);

        var item = (await h.GetAsync(id))!;
        item.Status.Should().Be(WorkStatus.Completed);
        item.Outcome.Should().Contain("dev-stub");
        item.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task A_terminal_item_cannot_be_failed_or_completed_the_other_way()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync();
        var lease = (await h.ClaimAsync())!;
        await h.WithQueueAsync(q => q.CompleteAsync(id, lease.Generation, "{}", default));

        (await h.WithQueueAsync(q => q.FailAsync(id, lease.Generation, "model_unavailable", false, null, default))).Should().Be(LeaseResult.Stale);
    }

    [Fact]
    public async Task Fail_is_idempotent_and_a_retryable_failure_requeues_until_attempts_run_out()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync(maxAttempts: 2);

        var first = (await h.ClaimAsync())!;
        (await h.WithQueueAsync(q => q.FailAsync(id, first.Generation, "model_unavailable", true, null, default))).Should().Be(LeaseResult.Applied);
        (await h.WithQueueAsync(q => q.FailAsync(id, first.Generation, "model_unavailable", true, null, default))).Should().Be(LeaseResult.AlreadyApplied);
        (await h.GetAsync(id))!.Status.Should().Be(WorkStatus.Queued);

        var second = (await h.ClaimAsync())!;
        second.Attempt.Should().Be(2);
        (await h.WithQueueAsync(q => q.FailAsync(id, second.Generation, "model_unavailable", true, null, default))).Should().Be(LeaseResult.Applied);
        (await h.WithQueueAsync(q => q.FailAsync(id, second.Generation, "model_unavailable", true, null, default))).Should().Be(LeaseResult.AlreadyApplied);

        var item = (await h.GetAsync(id))!;
        item.Status.Should().Be(WorkStatus.Failed);
        item.OutcomeCode.Should().Be("model_unavailable");
        item.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task A_non_retryable_failure_ends_the_item_at_once()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await h.EnqueueAsync(maxAttempts: 5);
        var lease = (await h.ClaimAsync())!;

        await h.WithQueueAsync(q => q.FailAsync(id, lease.Generation, "no_allowed_endpoint", false, null, default));

        (await h.GetAsync(id))!.Status.Should().Be(WorkStatus.Failed);
    }

    [Fact]
    public async Task The_platform_schema_holds_its_own_migration_history_and_the_queue_table()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        await using var connection = new Npgsql.NpgsqlConnection(h.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand(
            "SELECT string_agg(table_name, ',' ORDER BY table_name) FROM information_schema.tables WHERE table_schema = 'platform'", connection);

        var tables = (string)(await command.ExecuteScalarAsync())!;

        tables.Should().Contain("work_items").And.Contain("__EFMigrationsHistory");
    }

    [Fact]
    public async Task Enqueue_joins_the_open_transaction_so_a_rollback_leaves_no_work()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        using var scope = h.Scope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<WorkQueue>();

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            await queue.EnqueueAsync(new EnqueueRequest("agent-request", "owl", "{}", "rolled-back", h.Clock.GetUtcNow().AddMinutes(1), 2), default);
            await transaction.RollbackAsync();
        }

        (await h.ClaimAsync()).Should().BeNull();
        await using var connection = new Npgsql.NpgsqlConnection(h.ConnectionString);
        await connection.OpenAsync();
        await using var count = new Npgsql.NpgsqlCommand("SELECT count(*) FROM platform.work_items", connection);
        (await count.ExecuteScalarAsync()).Should().Be(0L);
    }

    [Fact]
    public async Task The_migration_Down_removes_the_queue_table_and_Up_restores_it()
    {
        await using var h = await PlatformHarness.CreateAsync(database, fakeClock: true);
        using var scope = h.Scope();
        var migrator = scope.ServiceProvider.GetRequiredService<PlatformDbContext>().GetService<IMigrator>();

        await migrator.MigrateAsync("0");
        (await TableExistsAsync(h.ConnectionString)).Should().BeFalse();

        await migrator.MigrateAsync();
        (await TableExistsAsync(h.ConnectionString)).Should().BeTrue();
    }

    private static async Task<bool> TableExistsAsync(string connectionString)
    {
        await using var connection = new Npgsql.NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand("SELECT to_regclass('platform.work_items') IS NOT NULL", connection);
        return (bool)(await command.ExecuteScalarAsync())!;
    }
}
