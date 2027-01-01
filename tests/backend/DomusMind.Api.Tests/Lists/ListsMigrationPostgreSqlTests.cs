using DomusMind.Api.Tests.Languages;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Api.Tests.Lists;

public sealed class ListsMigrationPostgreSqlTests
{
    private sealed class FailingParticipant(ListsEventCommitParticipant inner) : IEventLogCommitParticipant
    {
        public bool Owns(IAggregateRoot aggregate) => inner.Owns(aggregate);

        public async Task SaveAsync(System.Data.Common.DbConnection connection,
            System.Data.Common.DbTransaction transaction, CancellationToken cancellationToken)
        {
            await inner.SaveAsync(connection, transaction, cancellationToken);
            throw new InvalidOperationException("Synthetic failure after module save.");
        }
    }

    [Fact]
    public async Task Module_rows_and_core_event_log_commit_or_roll_back_together()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"lists_atomic_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();
            await using (var module = new ListsDbContext(ListsPersistence.Options(connectionString)))
                await module.Database.MigrateAsync();

            await WriteListAsync(connectionString, false);
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_lists")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_list_items")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'SharedList'")).Should().Be(2);

            var write = () => WriteListAsync(connectionString, true);
            await write.Should().ThrowAsync<InvalidOperationException>();
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_lists")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'SharedList'")).Should().Be(2);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task WriteListAsync(string connectionString, bool fail)
    {
        await using var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options);
        await using var module = new ListsDbContext(ListsPersistence.Options(connectionString));
        var list = SharedList.Create(ListId.New(), FamilyId.New(), ListName.Create("Synthetic list"),
            ListKind.Create("shopping"), null, null, null, DateTime.UtcNow);
        list.AddItem(ListItemId.New(), ListItemName.Create("Synthetic item"), null, null, DateTime.UtcNow);
        module.SharedLists.Add(list);
        var participant = new ListsEventCommitParticipant(module);
        IEventLogCommitParticipant selected = fail ? new FailingParticipant(participant) : participant;
        await new EventLogWriter(core, participants: [selected]).WriteAsync([list]);
    }

    [Fact]
    public async Task Up_and_down_keep_lists_and_items()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"lists_test_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();

            var list = Guid.NewGuid();
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.shared_lists (id, family_id, name, kind, created_at_utc, version, is_archived)
                VALUES ('{list}', '{Guid.NewGuid()}', 'Synthetic list', 'shopping', now(), 1, false);
                INSERT INTO public.shared_list_items
                    (id, shared_list_id, name, checked, "order", updated_at_utc, importance)
                VALUES ('{Guid.NewGuid()}', '{list}', 'Synthetic item', false, 0, now(), false);
                INSERT INTO public.shared_list_items
                    (id, shared_list_id, name, checked, "order", updated_at_utc, importance, repeat)
                VALUES ('{Guid.NewGuid()}', '{list}', 'Repeated item', false, 1, '2026-11-05T10:00:00Z', false, 'Monthly');
                """);

            await using var module = new ListsDbContext(ListsPersistence.Options(connectionString));
            await module.Database.MigrateAsync();
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_lists")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_list_items")).Should().Be(2);
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_lists WHERE visibility = 'Shared' AND created_by_member_id IS NULL")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_list_items WHERE repeat_set_on = '2026-11-05'"))
                .Should().Be(1, "an existing repeat starts on the last day on which its item changed");
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.shared_list_items WHERE repeat_set_on IS NULL")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM lists.\"__EFMigrationsHistory\""))
                .Should().Be(module.Database.GetMigrations().Count());
            (await CountAsync(connectionString, "SELECT count(*) FROM pg_tables WHERE schemaname = 'public' AND tablename LIKE 'shared_list%'"))
                .Should().Be(0);

            await module.GetService<IMigrator>().MigrateAsync("0");
            (await CountAsync(connectionString, "SELECT count(*) FROM public.shared_lists")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.shared_list_items")).Should().Be(2);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task<long> CountAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
