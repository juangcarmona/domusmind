using DomusMind.Modules.Removals;
using DomusMind.Modules.Removals.Contracts;
using DomusMind.Modules.Removals.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Knowledge.Tests;

/// <summary>The core-wide removal ledger (ADR-0027): names what was removed, never its content, in its own database.</summary>
[Collection(ServerCollection.Name)]
public sealed class RemovalLedgerTests(TestServer server)
{
    private static ServiceProvider Services(string ledger, string core)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:removals"] = ledger,
            ["ConnectionStrings:domusmind"] = core,
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddRemovalsModule(configuration);
        return services.BuildServiceProvider();
    }

    private async Task<(ServiceProvider Provider, string Ledger, string Core)> StartedAsync()
    {
        var ledger = await server.CreateDatabaseAsync("removals");
        var core = await server.CreateDatabaseAsync("core");
        var provider = Services(ledger, core);
        await RemovalsModule.MigrateRemovalsAsync(provider, CancellationToken.None);
        return (provider, ledger, core);
    }

    [Fact]
    public async Task A_record_reads_back_by_sequence_in_the_order_it_was_written()
    {
        var (provider, _, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();

        var first = await ledger.RecordAsync(new NewRemoval("document-version", "doc-1", RemovalReasons.Withdrawn, Retired: false), CancellationToken.None);
        var second = await ledger.RecordAsync(new NewRemoval("document-version", "doc-2", RemovalReasons.Deleted, Retired: true), CancellationToken.None);

        second.Sequence.Should().BeGreaterThan(first.Sequence);
        var all = await ledger.ReadAllAsync(CancellationToken.None);
        all.Select(r => r.SourceId).Should().Equal("doc-1", "doc-2");
        all[1].Retired.Should().BeTrue();
        all[0].ReasonKind.Should().Be(RemovalReasons.Withdrawn);

        var since = await ledger.ReadSinceAsync(first.Sequence, CancellationToken.None);
        since.Should().ContainSingle().Which.SourceId.Should().Be("doc-2");
        (await ledger.ReadSinceAsync(second.Sequence, CancellationToken.None)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_writer_waits_while_another_ledger_writer_is_in_its_transaction()
    {
        var (provider, ledgerConnection, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();

        await using var holder = new Npgsql.NpgsqlConnection(ledgerConnection);
        await holder.OpenAsync();
        await using var transaction = await holder.BeginTransactionAsync();
        await using (var command = new Npgsql.NpgsqlCommand("SELECT pg_advisory_xact_lock(@key)", holder, transaction))
        {
            command.Parameters.AddWithValue("key", 0x726D766CL);
            await command.ExecuteNonQueryAsync();
        }

        var write = ledger.RecordAsync(new NewRemoval("document-version", "doc-1", RemovalReasons.Withdrawn, Retired: false), CancellationToken.None);
        (await Task.WhenAny(write, Task.Delay(TimeSpan.FromMilliseconds(700)))).Should().NotBe(write, "records must commit in sequence order");

        await transaction.CommitAsync();
        (await write.WaitAsync(TimeSpan.FromSeconds(10))).SourceId.Should().Be("doc-1");
    }

    [Fact]
    public async Task A_record_stamps_the_removal_time_from_the_clock()
    {
        var (provider, _, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();
        var before = DateTimeOffset.UtcNow.AddSeconds(-5);

        var record = await ledger.RecordAsync(new NewRemoval("document-version", "doc-3", RemovalReasons.Expired, false), CancellationToken.None);

        record.RemovedAt.Should().BeAfter(before).And.BeBefore(DateTimeOffset.UtcNow.AddSeconds(5));
    }

    [Fact]
    public async Task The_ledger_table_has_no_column_that_could_hold_content()
    {
        var (provider, ledgerConnection, _) = await StartedAsync();
        await using var _p = provider;

        var columns = await Sql.ColumnAsync(ledgerConnection,
            "SELECT column_name FROM information_schema.columns WHERE table_schema='removals' AND table_name='records' ORDER BY ordinal_position");

        columns.Should().Equal("sequence", "source_kind", "source_id", "reason_kind", "removed_at", "retired", "member_id");
        var textColumns = await Sql.ColumnAsync(ledgerConnection,
            "SELECT column_name FROM information_schema.columns WHERE table_schema='removals' AND table_name='records' AND data_type IN ('text','jsonb','json','bytea') ");
        textColumns.Should().BeEmpty("a record names the source, never its content (ADR-0027 decision 5)");
    }

    [Fact]
    public async Task An_unknown_reason_or_an_oversized_source_is_refused_before_anything_is_written()
    {
        var (provider, _, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();

        var unknownReason = () => ledger.RecordAsync(new NewRemoval("document-version", "doc-4", "because", false), CancellationToken.None);
        var tooLong = () => ledger.RecordAsync(new NewRemoval("document-version", new string('x', 500), RemovalReasons.Deleted, false), CancellationToken.None);

        await unknownReason.Should().ThrowAsync<ArgumentException>();
        await tooLong.Should().ThrowAsync<ArgumentException>();
        (await ledger.ReadAllAsync(CancellationToken.None)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_member_scoped_record_keeps_its_member_and_a_lift_follows_its_restriction_in_ledger_order()
    {
        var (provider, _, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();
        var member = Guid.NewGuid().ToString("D");

        var restricted = await ledger.RecordAsync(new NewRemoval("documents", "doc-1", RemovalReasons.Restricted, false, member), CancellationToken.None);
        var lifted = await ledger.RecordAsync(new NewRemoval("documents", "doc-1", RemovalReasons.Lifted, false, member), CancellationToken.None);
        await ledger.RecordAsync(new NewRemoval("documents", "doc-2", RemovalReasons.Deleted, true), CancellationToken.None);

        restricted.MemberId.Should().Be(member);
        lifted.Sequence.Should().BeGreaterThan(restricted.Sequence);
        var forDocument = await ledger.ReadSourceAsync("documents", "doc-1", CancellationToken.None);
        forDocument.Select(r => (r.ReasonKind, r.MemberId)).Should().Equal((RemovalReasons.Restricted, member), (RemovalReasons.Lifted, member));
        (await ledger.ReadAllAsync(CancellationToken.None)).Last().MemberId.Should().BeNull();
    }

    [Theory]
    [InlineData(RemovalReasons.Lifted, null, false)]
    [InlineData(RemovalReasons.Deleted, "member", false)]
    [InlineData(RemovalReasons.Withdrawn, "member", false)]
    [InlineData(RemovalReasons.Restricted, "member", true)]
    public async Task A_lift_names_a_member_and_a_member_record_is_never_a_retirement_or_a_whole_source_reason(string reason, string? member, bool retired)
    {
        var (provider, _, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var ledger = scope.ServiceProvider.GetRequiredService<IRemovalLedger>();

        var write = () => ledger.RecordAsync(new NewRemoval("documents", "doc-1", reason, retired, member), CancellationToken.None);

        await write.Should().ThrowAsync<ArgumentException>();
        (await ledger.ReadAllAsync(CancellationToken.None)).Should().BeEmpty();
    }

    [Fact]
    public async Task The_database_itself_refuses_a_lift_without_a_member_and_a_member_on_a_whole_source_reason()
    {
        var (provider, ledgerConnection, _) = await StartedAsync();
        await using var _p = provider;

        var lift = () => Sql.ScalarAsync<long>(ledgerConnection,
            "INSERT INTO removals.records (source_kind, source_id, reason_kind, removed_at, retired) VALUES ('documents','d','lifted', now(), false) RETURNING sequence");
        var deleted = () => Sql.ScalarAsync<long>(ledgerConnection,
            "INSERT INTO removals.records (source_kind, source_id, reason_kind, removed_at, retired, member_id) VALUES ('documents','d','deleted', now(), false, 'm') RETURNING sequence");

        await lift.Should().ThrowAsync<Npgsql.PostgresException>();
        await deleted.Should().ThrowAsync<Npgsql.PostgresException>();
    }

    [Fact]
    public async Task The_ledger_lives_in_a_database_other_than_the_core_database()
    {
        var (provider, ledgerConnection, coreConnection) = await StartedAsync();
        await using var _p = provider;

        (await Sql.ScalarAsync<string>(ledgerConnection, "SELECT to_regclass('removals.records')::text")).Should().NotBeNull();
        (await Sql.ScalarAsync<string>(coreConnection, "SELECT to_regclass('removals.records')::text")).Should().BeNull("the core database never holds the ledger");

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RemovalsDbContext>();
        db.Database.GetDbConnection().Database.Should().NotBe(new Npgsql.NpgsqlConnectionStringBuilder(coreConnection).Database);
    }

    [Fact]
    public async Task Composition_refuses_a_ledger_connection_that_is_the_core_database()
    {
        var core = await server.CreateDatabaseAsync("core");

        var same = () => Services(core, core);

        same.Should().Throw<InvalidOperationException>().WithMessage("*removals*core*");
    }

    [Fact]
    public void Composition_refuses_a_missing_ledger_connection_string()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = "Host=localhost;Database=core" }).Build();

        var act = () => new ServiceCollection().AddRemovalsModule(configuration);

        act.Should().Throw<InvalidOperationException>().WithMessage("*removals*");
    }

    [Fact]
    public async Task The_removals_model_has_no_pending_changes_and_its_history_table_is_in_its_schema()
    {
        var (provider, ledgerConnection, _) = await StartedAsync();
        await using var _p = provider;
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RemovalsDbContext>();

        db.Database.HasPendingModelChanges().Should().BeFalse();
        (await Sql.ScalarAsync<string>(ledgerConnection, "SELECT to_regclass('removals.\"__EFMigrationsHistory\"')::text")).Should().NotBeNull();
    }
}
