using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Domain;
using DomusMind.Modules.Knowledge.Handoffs;
using DomusMind.Modules.Knowledge.Indexing;
using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Knowledge.Removal;
using DomusMind.Modules.Knowledge.Search;
using DomusMind.Modules.Removals.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DomusMind.Knowledge.Tests;

/// <summary>
/// Removals stay in effect (BR-REMOVAL-SURVIVES-RESTORE, ADR-0027): the module reconciles against the core-wide ledger at start,
/// after a restore and after a rebuild, and its reads stay closed until the latest record has been applied.
/// </summary>
[Collection(ServerCollection.Name)]
public sealed class RemovalReconciliationTests(TestServer server)
{
    private static PermittedScope Scope(params string[] sourceIds) =>
        (PermittedScope)Activator.CreateInstance(
            typeof(PermittedScope), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null,
            [(IReadOnlyList<PermittedVersion>)sourceIds.Select(id => new PermittedVersion(RemovalWorld.Documents, id, "v1")).ToList()], null)!;

    private static async Task<SearchResult> SearchAsync(RemovalWorld world, params string[] permitted)
    {
        using var scope = world.Provider.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<KnowledgeSearch>().SearchAsync(Scope(permitted), "boiler service contract", 5, CancellationToken.None);
    }

    private static async Task<RemovalWorld> WorldWithTwoSourcesAsync(TestServer server)
    {
        var world = await RemovalWorld.CreateAsync(server);
        await world.IndexAsync("boiler-contract");
        await world.IndexAsync("garden-plan", text: "Tomatoes and basil go into the raised beds in May.");
        await world.RecordMemoryFromAsync("boiler-contract");
        await world.RecordMemoryFromAsync("garden-plan", "Garden planting dates.");
        return world;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_rolled_back_ledger_closes_reads_until_the_applied_record_returns(bool restart)
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        var removal = await world.RemoveAsync("boiler-contract", RemovalReasons.Deleted, retired: true);
        await world.StartGuardAsync();
        (await world.IsOpenAsync()).Should().BeTrue();
        await Sql.ScalarAsync<int>(world.LedgerConnection, $"DELETE FROM removals.records WHERE sequence = {removal.Sequence}");

        if (restart) await world.RestartAsync();

        (await world.IsOpenAsync()).Should().BeFalse("the ledger is missing a removal already applied by Knowledge");
        (await SearchAsync(world, "garden-plan")).MeaningAvailable.Should().BeFalse();

        await Sql.ScalarAsync<int>(world.LedgerConnection, $"""
            INSERT INTO removals.records (sequence, source_kind, source_id, reason_kind, removed_at, retired)
            OVERRIDING SYSTEM VALUE VALUES ({removal.Sequence}, 'documents', 'boiler-contract', 'deleted', now(), true)
            """);
        (await world.IsOpenAsync()).Should().BeTrue();
    }

    [Fact]
    public async Task At_start_a_withdrawn_source_loses_its_passages_and_derived_memory_and_other_sources_stay()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        var record = await world.RemoveAsync("boiler-contract");

        await world.StartGuardAsync();

        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Withdrawn);
        (await world.CountAsync("passages", "text LIKE 'The boiler%'")).Should().Be(0);
        (await world.CountAsync("memory_entries", "source_record_id = 'boiler-contract'")).Should().Be(0);
        (await world.StateOfAsync("garden-plan")).Should().Be(KnowledgeSourceStates.Published);
        (await world.CountAsync("passages")).Should().Be(1);
        (await world.CountAsync("memory_entries")).Should().Be(1);
        (await Sql.ScalarAsync<long>(world.KnowledgeConnection, "SELECT last_applied_sequence FROM knowledge.reconciliation_state")).Should().Be(record.Sequence);
        (await Sql.ScalarAsync<string>(world.KnowledgeConnection, "SELECT status FROM knowledge.reconciliation_state")).Should().Be("applied");
    }

    [Theory]
    [InlineData(RemovalReasons.Withdrawn, false, KnowledgeSourceStates.Withdrawn)]
    [InlineData(RemovalReasons.Expired, false, KnowledgeSourceStates.Withdrawn)]
    [InlineData(RemovalReasons.Revoked, false, KnowledgeSourceStates.Withdrawn)]
    [InlineData(RemovalReasons.Deleted, true, KnowledgeSourceStates.Retired)]
    public async Task Withdrawn_expired_and_retired_sources_stay_denied_even_when_the_owning_module_still_permits_them(string reason, bool retired, string expected)
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.RemoveAsync("boiler-contract", reason, retired);
        await world.StartGuardAsync();

        var result = await SearchAsync(world, "boiler-contract", "garden-plan");

        (await world.StateOfAsync("boiler-contract")).Should().Be(expected);
        result.ReadsOpen.Should().BeTrue();
        result.Passages.Should().NotContain(p => p.SourceId == "boiler-contract");
    }

    [Fact]
    public async Task A_removal_recorded_while_running_applies_before_the_next_read_is_answered()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.StartGuardAsync();
        (await SearchAsync(world, "boiler-contract")).Passages.Should().NotBeEmpty();

        await world.RemoveAsync("boiler-contract");
        var result = await SearchAsync(world, "boiler-contract");

        result.ReadsOpen.Should().BeTrue();
        result.Passages.Should().BeEmpty("reads open only after the latest record has been applied");
        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Withdrawn);
    }

    [Fact]
    public async Task After_a_restore_of_an_older_knowledge_schema_the_removed_source_and_its_derivatives_stay_denied()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.StartGuardAsync();
        await world.BackUpAsync();
        await world.RemoveAsync("boiler-contract");
        await world.StartGuardAsync();
        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Withdrawn);

        await world.RestoreAsync();
        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Published, "the restore brought the old row back");
        (await world.CountAsync("memory_entries", "source_record_id = 'boiler-contract'")).Should().Be(1);
        await world.RestartAsync();
        await world.StartGuardAsync();

        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Withdrawn);
        (await world.CountAsync("passages", "text LIKE 'The boiler%'")).Should().Be(0);
        (await world.CountAsync("memory_entries", "source_record_id = 'boiler-contract'")).Should().Be(0);
        (await SearchAsync(world, "boiler-contract", "garden-plan")).Passages.Should().OnlyContain(p => p.SourceId == "garden-plan");
    }

    [Fact]
    public async Task Reads_before_the_restart_reconciliation_still_apply_the_ledger_first()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.StartGuardAsync();
        await world.BackUpAsync();
        await world.RemoveAsync("boiler-contract");
        await world.StartGuardAsync();
        await world.RestoreAsync();
        await world.RestartAsync();

        var result = await SearchAsync(world, "boiler-contract");

        result.Passages.Should().BeEmpty("a read that arrives before the start pass completes catches up from the ledger itself");
    }

    [Fact]
    public async Task After_an_index_rebuild_a_withdrawn_expired_or_retired_source_is_not_indexed_again()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.IndexAsync("expired-offer");
        await world.IndexAsync("retired-letter");
        await world.RemoveAsync("boiler-contract");
        await world.RemoveAsync("expired-offer", RemovalReasons.Expired);
        await world.RemoveAsync("retired-letter", RemovalReasons.Deleted, retired: true);

        using (var scope = world.Provider.CreateScope())
            (await scope.ServiceProvider.GetRequiredService<KnowledgeRebuild>().RebuildAsync(CancellationToken.None)).Should().BeTrue();

        (await world.CountAsync("passages")).Should().Be(0, "a rebuild deletes every passage");
        foreach (var id in new[] { "boiler-contract", "expired-offer", "retired-letter" })
        {
            var again = () => world.IndexAsync(id);
            await again.Should().ThrowAsync<SourceNotPublishableException>($"{id} is named in the ledger");
        }

        await world.IndexAsync("garden-plan");
        (await world.StateOfAsync("garden-plan")).Should().Be(KnowledgeSourceStates.Published);
        (await world.StateOfAsync("retired-letter")).Should().Be(KnowledgeSourceStates.Retired);
        (await world.StateOfAsync("expired-offer")).Should().Be(KnowledgeSourceStates.Withdrawn);
    }

    [Fact]
    public async Task A_rebuild_after_a_same_dimension_revision_change_reseals_the_index_and_reapplies_the_ledger()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.RemoveAsync("boiler-contract");
        await world.RestartAsync(embeddingRevision: "new-weights");

        var before = await SearchAsync(world, "garden-plan");
        before.MeaningAvailable.Should().BeFalse();
        Func<Task> blocked = () => world.IndexAsync("garden-plan");
        await blocked.Should().ThrowAsync<EmbeddingProfileMismatchException>();

        (await DomusMind.Modules.Knowledge.KnowledgeModule.RebuildIndexAsync(world.Provider, CancellationToken.None)).Should().BeTrue();
        (await world.CountAsync("passages")).Should().Be(0);
        Func<Task> withdrawn = () => world.IndexAsync("boiler-contract");
        await withdrawn.Should().ThrowAsync<SourceNotPublishableException>();
        await world.IndexAsync("garden-plan", text: "The garden boiler service record.");
        var after = await SearchAsync(world, "boiler-contract", "garden-plan");
        after.MeaningAvailable.Should().BeTrue();
        after.Passages.Should().ContainSingle().Which.SourceId.Should().Be("garden-plan");
    }

    [Fact]
    public async Task The_rebuild_command_of_the_module_fails_closed_when_the_ledger_cannot_be_read_and_never_trusts_the_old_bookkeeping()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.RemoveAsync("retired-letter", RemovalReasons.Deleted, retired: true);
        await world.StartGuardAsync();
        world.Switch.Down = true;

        var rebuilt = await DomusMind.Modules.Knowledge.KnowledgeModule.RebuildIndexAsync(world.Provider, CancellationToken.None);

        rebuilt.Should().BeFalse();
        (await world.CountAsync("passages")).Should().Be(0);
        (await world.IsOpenAsync()).Should().BeFalse();
        var publish = () => world.IndexAsync("retired-letter");
        await publish.Should().ThrowAsync<KnowledgeClosedException>("with the ledger down nothing is indexed, so a retired identity cannot slip in");

        world.Switch.Down = false;
        (await world.IsOpenAsync()).Should().BeTrue();
        var afterwards = () => world.IndexAsync("retired-letter");
        await afterwards.Should().ThrowAsync<SourceNotPublishableException>();
    }

    [Fact]
    public async Task A_withdrawn_memory_entry_stays_withdrawn_after_an_older_backup_is_restored()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.StartGuardAsync();
        await world.BackUpAsync();
        Guid entry;
        using (var scope = world.Provider.CreateScope())
        {
            entry = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>().MemoryEntries.Single(e => e.SourceRecordId == "garden-plan").Id.Value;
            var withdrawn = await scope.ServiceProvider.GetRequiredService<MemoryEntries>().WithdrawAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), entry, CancellationToken.None);
            withdrawn.IsOk.Should().BeTrue(withdrawn.Code);
        }

        await world.RestoreAsync();
        (await world.CountAsync("memory_entries", $"id = '{entry}'")).Should().Be(1, "the restore brought the old row back");
        await world.RestartAsync();
        await world.StartGuardAsync();

        (await world.CountAsync("memory_entries", $"id = '{entry}'")).Should().Be(0);
        (await world.CountAsync("memory_entries", "source_record_id = 'boiler-contract'")).Should().Be(1, "other entries stay");
    }

    [Fact]
    public async Task A_retired_identity_cannot_be_published_even_before_its_first_publication()
    {
        await using var world = await RemovalWorld.CreateAsync(server);
        await world.RemoveAsync("never-published", RemovalReasons.Deleted, retired: true);

        var publish = () => world.IndexAsync("never-published");

        await publish.Should().ThrowAsync<SourceNotPublishableException>();
        (await world.CountAsync("passages")).Should().Be(0);
        (await world.StateOfAsync("never-published")).Should().Be(KnowledgeSourceStates.Retired);
    }

    [Fact]
    public async Task A_retired_source_stays_retired_when_a_later_record_names_it_again_without_retiring()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.RemoveAsync("boiler-contract", RemovalReasons.Deleted, retired: true);
        await world.RemoveAsync("boiler-contract", RemovalReasons.Withdrawn, retired: false);

        await world.StartGuardAsync();

        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Retired);
    }

    [Fact]
    public async Task A_ledger_record_grants_nothing()
    {
        await using var world = await RemovalWorld.CreateAsync(server);
        await world.RemoveAsync("unknown-document");
        await world.StartGuardAsync();

        (await world.StateOfAsync("unknown-document")).Should().NotBe(KnowledgeSourceStates.Published);
        (await world.CountAsync("passages")).Should().Be(0);
        (await SearchAsync(world, "unknown-document")).Passages.Should().BeEmpty("naming a source in the ledger never makes it readable");
        (await world.CountAsync("memory_entries")).Should().Be(0);
    }

    [Fact]
    public async Task Reconciling_twice_changes_nothing()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        var record = await world.RemoveAsync("boiler-contract");
        await world.StartGuardAsync();
        var applied = await Sql.ScalarAsync<string>(world.KnowledgeConnection, "SELECT applied_at::text FROM knowledge.reconciliation_state");

        await world.RestartAsync();
        await world.StartGuardAsync();

        (await Sql.ScalarAsync<long>(world.KnowledgeConnection, "SELECT last_applied_sequence FROM knowledge.reconciliation_state")).Should().Be(record.Sequence);
        (await world.CountAsync("passages")).Should().Be(1);
        applied.Should().NotBeNull();
    }

    [Fact]
    public async Task When_the_ledger_cannot_be_read_reads_stay_closed_and_the_operator_is_told()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        world.Switch.Down = true;

        await world.StartGuardAsync();

        (await world.IsOpenAsync()).Should().BeFalse();
        var search = await SearchAsync(world, "boiler-contract", "garden-plan");
        search.ReadsOpen.Should().BeFalse();
        search.Passages.Should().BeEmpty();
        using (var scope = world.Provider.CreateScope())
        {
            var reader = scope.ServiceProvider.GetRequiredService<MemoryReader>();
            var list = () => reader.ListAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), null, CancellationToken.None);
            await list.Should().ThrowAsync<KnowledgeClosedException>();
            var receiver = scope.ServiceProvider.GetRequiredService<HandoffReceiver>();
            var open = () => receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), Guid.NewGuid(), CancellationToken.None);
            await open.Should().ThrowAsync<KnowledgeClosedException>();
        }

        world.Logs.Lines.Should().Contain(l => l.Level >= LogLevel.Error && l.Message.Contains("removal ledger"), "the operator needs a report");
    }

    [Fact]
    public async Task Reads_reopen_once_the_ledger_can_be_read_again_and_the_removal_is_applied()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.RemoveAsync("boiler-contract");
        world.Switch.Down = true;
        await world.StartGuardAsync();
        (await world.IsOpenAsync()).Should().BeFalse();

        world.Switch.Down = false;

        (await world.IsOpenAsync()).Should().BeTrue();
        (await world.StateOfAsync("boiler-contract")).Should().Be(KnowledgeSourceStates.Withdrawn);
    }

    [Fact]
    public async Task A_ledger_that_goes_down_after_start_closes_reads_again()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.StartGuardAsync();
        (await world.IsOpenAsync()).Should().BeTrue();

        world.Switch.Down = true;

        (await world.IsOpenAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Indexing_stops_while_the_ledger_is_unreadable_and_writes_nothing()
    {
        await using var world = await RemovalWorld.CreateAsync(server);
        world.Switch.Down = true;

        var index = () => world.IndexAsync("boiler-contract");

        await index.Should().ThrowAsync<KnowledgeClosedException>();
        (await world.CountAsync("sources")).Should().Be(0);
        (await world.CountAsync("passages")).Should().Be(0);
    }

    [Fact]
    public async Task Memory_cannot_be_recorded_from_a_removed_source()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.RemoveAsync("boiler-contract");
        await world.StartGuardAsync();
        using var scope = world.Provider.CreateScope();
        var entries = scope.ServiceProvider.GetRequiredService<MemoryEntries>();

        var outcome = await entries.RecordAsync(
            MemoryWorld.Actor(MemoryWorld.AliceActor),
            new RecordMemoryRequest(MemoryTypes.SessionContext, MemoryActors.Household, "Summary of the contract.", DateTimeOffset.UtcNow.AddDays(5),
                new MemorySourceRef(RemovalWorld.Documents, "boiler-contract", "v1")),
            CancellationToken.None);

        outcome.IsOk.Should().BeFalse();
        outcome.Code.Should().Be("memory.source_removed");
    }

    [Fact]
    public async Task A_handoff_listing_memory_derived_from_a_removed_source_becomes_incomplete()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        Guid entry;
        using (var scope = world.Provider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();
            entry = db.MemoryEntries.Single(e => e.SourceRecordId == "boiler-contract").Id.Value;
            var sealedHandoff = await scope.ServiceProvider.GetRequiredService<HandoffSender>()
                .SealAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), new SealHandoffRequest(MemoryWorld.SessionB, "Check the boiler contract.", [entry]), CancellationToken.None);
            sealedHandoff.IsOk.Should().BeTrue(sealedHandoff.Code);
            await world.RemoveAsync("boiler-contract");

            var opening = await scope.ServiceProvider.GetRequiredService<HandoffReceiver>()
                .OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), sealedHandoff.Value!.Id, CancellationToken.None);

            opening.Value!.Complete.Should().BeFalse();
            opening.Value.MissingEntryIds.Should().Equal(entry);
            opening.Value.Entries.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task The_start_pass_purges_memory_that_expired()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await Sql.ScalarAsync<long>(world.KnowledgeConnection, "UPDATE knowledge.memory_entries SET expires_at = now() - interval '1 day' WHERE source_record_id = 'garden-plan' RETURNING 1");

        await world.StartGuardAsync();

        (await world.CountAsync("memory_entries")).Should().Be(1);
    }

    [Fact]
    public async Task The_start_pass_records_the_database_identity_and_logs_a_restore_when_it_changes()
    {
        await using var world = await WorldWithTwoSourcesAsync(server);
        await world.StartGuardAsync();
        (await Sql.ScalarAsync<string>(world.KnowledgeConnection, "SELECT database_identity FROM knowledge.reconciliation_state")).Should().NotBeNullOrEmpty();
        await Sql.ScalarAsync<long>(world.KnowledgeConnection, "UPDATE knowledge.reconciliation_state SET database_identity = 'another-database' RETURNING 1");

        await world.RestartAsync();
        await world.StartGuardAsync();

        world.Logs.Lines.Should().Contain(l => l.Message.Contains("restored"));
    }
}
