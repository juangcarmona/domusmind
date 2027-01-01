using DomusMind.Api.Tests.Languages;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Api.Tests.Calendar;

public sealed class CalendarMigrationPostgreSqlTests
{
    private static readonly string[] Tables =
    [
        "calendar_events", "calendar_subscriptions", "calendar_timeline_notes", "external_calendar_connections",
        "external_calendar_feeds", "external_calendar_entries", "external_calendar_oauth_transactions",
    ];

    private sealed class FailingParticipant(CalendarEventCommitParticipant inner) : IEventLogCommitParticipant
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
        var name = $"calendar_atomic_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();
            await using (var module = new CalendarDbContext(CalendarPersistence.Options(connectionString)))
                await module.Database.MigrateAsync();

            await WritePlanAsync(connectionString, false);
            (await CountAsync(connectionString, "SELECT count(*) FROM calendar.calendar_events")).Should().Be(1);
            var logged = await CountAsync(connectionString,
                "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'CalendarEvent'");
            logged.Should().BeGreaterThan(0);

            var write = () => WritePlanAsync(connectionString, true);
            await write.Should().ThrowAsync<InvalidOperationException>();
            (await CountAsync(connectionString, "SELECT count(*) FROM calendar.calendar_events")).Should().Be(1);
            (await CountAsync(connectionString,
                "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'CalendarEvent'")).Should().Be(logged);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task WritePlanAsync(string connectionString, bool fail)
    {
        await using var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options);
        await using var module = new CalendarDbContext(CalendarPersistence.Options(connectionString));
        var plan = CalendarEvent.Create(CalendarEventId.New(), FamilyId.New(), EventTitle.Create("Synthetic plan"), null,
            EventTime.Day(new DateOnly(2027, 1, 18)), HexColor.From("#3B82F6"), DateTime.UtcNow);
        module.CalendarEvents.Add(plan);
        var participant = new CalendarEventCommitParticipant(module);
        IEventLogCommitParticipant selected = fail ? new FailingParticipant(participant) : participant;
        await new EventLogWriter(core, participants: [selected]).WriteAsync([plan]);
    }

    [Fact]
    public async Task Up_and_down_keep_every_calendar_table_with_its_rows_and_foreign_key()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"calendar_test_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();

            var connection = Guid.NewGuid();
            foreach (var table in Tables)
            {
                var overrides = table switch
                {
                    "external_calendar_connections" => new Dictionary<string, object> { ["id"] = connection },
                    "external_calendar_feeds" => new Dictionary<string, object> { ["connection_id"] = connection },
                    _ => new Dictionary<string, object>(),
                };
                await InsertRowAsync(connectionString, "public", table, overrides);
            }

            await using var module = new CalendarDbContext(CalendarPersistence.Options(connectionString));
            await module.Database.MigrateAsync();
            foreach (var table in Tables)
                (await CountAsync(connectionString, $"SELECT count(*) FROM calendar.{table}")).Should().Be(1, table);
            (await CountAsync(connectionString, "SELECT count(*) FROM calendar.\"__EFMigrationsHistory\"")).Should().Be(6);
            (await CountAsync(connectionString, "SELECT count(*) FROM calendar.external_calendar_feeds WHERE default_sharing_label IS NULL AND share_with_household IS NULL")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM calendar.external_calendar_entries WHERE sharing_override_mode IS NULL AND sharing_override_label IS NULL")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM calendar.external_calendar_entries WHERE provider_sensitivity IS NULL")).Should().Be(1);
            (await CountAsync(connectionString,
                "SELECT count(*) FROM pg_tables WHERE schemaname = 'public' AND (tablename LIKE 'calendar\\_%' OR tablename LIKE 'external\\_calendar\\_%')"))
                .Should().Be(0);
            (await CountAsync(connectionString, """
                SELECT count(*) FROM pg_constraint c JOIN pg_namespace n ON n.oid = c.connamespace
                WHERE c.contype = 'f' AND n.nspname = 'calendar' AND c.conrelid = 'calendar.external_calendar_feeds'::regclass
                """)).Should().Be(1);

            await module.GetService<IMigrator>().MigrateAsync("0");
            foreach (var table in Tables)
                (await CountAsync(connectionString, $"SELECT count(*) FROM public.{table}")).Should().Be(1, table);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    /// <summary>Inserts one row, supplying a synthetic value for every required column without a default.</summary>
    private static async Task InsertRowAsync(string connectionString, string schema, string table,
        Dictionary<string, object> overrides)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var columns = new List<(string Name, string Type)>();
        await using (var describe = new NpgsqlCommand("""
            SELECT column_name, data_type FROM information_schema.columns
            WHERE table_schema = @s AND table_name = @t AND is_nullable = 'NO' AND column_default IS NULL AND NOT is_generated = 'ALWAYS'
            """, connection))
        {
            describe.Parameters.AddWithValue("s", schema);
            describe.Parameters.AddWithValue("t", table);
            await using var reader = await describe.ExecuteReaderAsync();
            while (await reader.ReadAsync()) columns.Add((reader.GetString(0), reader.GetString(1)));
        }
        foreach (var key in overrides.Keys.Where(key => columns.All(column => column.Name != key)))
            columns.Add((key, "uuid"));
        var names = string.Join(", ", columns.Select(column => $"\"{column.Name}\""));
        var values = string.Join(", ", columns.Select(column => overrides.TryGetValue(column.Name, out var value)
            ? $"'{value}'" : Synthetic(column.Type)));
        await using var insert = new NpgsqlCommand($"INSERT INTO {schema}.{table} ({names}) VALUES ({values})", connection);
        await insert.ExecuteNonQueryAsync();
    }

    private static string Synthetic(string dataType) => dataType switch
    {
        "uuid" => "gen_random_uuid()",
        "boolean" => "false",
        "integer" or "bigint" or "smallint" => "0",
        "date" => "current_date",
        "time without time zone" => "'09:00'",
        "jsonb" or "json" => "'[]'",
        var type when type.StartsWith("timestamp", StringComparison.Ordinal) => "now()",
        _ => "'synthetic'",
    };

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
