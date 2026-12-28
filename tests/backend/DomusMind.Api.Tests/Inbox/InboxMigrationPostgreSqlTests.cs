using DomusMind.Api.Tests.Languages;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Infrastructure.Events;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Inbox;
using DomusMind.Modules.Inbox.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Api.Tests.Inbox;

public sealed class InboxMigrationPostgreSqlTests
{
    private sealed class FailingParticipant(InboxEventCommitParticipant inner) : IEventLogCommitParticipant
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
    public async Task Module_row_and_core_event_log_commit_or_roll_back_together()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"inbox_atomic_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();
            await using (var module = new InboxDbContext(InboxPersistence.Options(connectionString)))
                await module.Database.MigrateAsync();

            await WriteItemAsync(connectionString, false);
            (await CountAsync(connectionString, "SELECT count(*) FROM inbox.inbox_items")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'InboxItem' ")).Should().Be(1);

            var write = () => WriteItemAsync(connectionString, true);
            await write.Should().ThrowAsync<InvalidOperationException>();
            (await CountAsync(connectionString, "SELECT count(*) FROM inbox.inbox_items")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'InboxItem' ")).Should().Be(1);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task WriteItemAsync(string connectionString, bool fail)
    {
        await using var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options);
        await using var module = new InboxDbContext(InboxPersistence.Options(connectionString));
        var item = InboxItem.Capture(InboxItemId.New(), FamilyId.New(), Guid.NewGuid(),
            "Synthetic note", DateTime.UtcNow);
        module.InboxItems.Add(item);
        var participant = new InboxEventCommitParticipant(module);
        IEventLogCommitParticipant selected = fail ? new FailingParticipant(participant) : participant;
        await new EventLogWriter(core, participants: [selected]).WriteAsync([item]);
    }

    [Fact]
    public async Task Up_and_down_keep_items_and_proposals()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"inbox_test_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();

            var item = Guid.NewGuid();
            var proposal = Guid.NewGuid();
            var family = Guid.NewGuid();
            var user = Guid.NewGuid();
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.inbox_items
                    (id, family_id, created_by_user_id, version, raw_text, created_at_utc, provider_fallback_occurred)
                VALUES ('{item}', '{family}', '{user}', '{Guid.NewGuid()}', 'Synthetic note', now(), false);
                INSERT INTO public.inbox_proposals (id, inbox_item_id, type, title, status)
                VALUES ('{proposal}', '{item}', 'Task', 'Synthetic proposal', 'Pending');
                """);

            await using var module = new InboxDbContext(InboxPersistence.Options(connectionString));
            await module.Database.MigrateAsync();
            (await CountAsync(connectionString, "SELECT count(*) FROM inbox.inbox_items")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM inbox.inbox_proposals")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM inbox.\"__EFMigrationsHistory\"")).Should().Be(1);

            await module.GetService<IMigrator>().MigrateAsync("0");
            (await CountAsync(connectionString, "SELECT count(*) FROM public.inbox_items")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.inbox_proposals")).Should().Be(1);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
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
