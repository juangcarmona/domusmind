using DomusMind.Api.Tests.Languages;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Tasks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Api.Tests.Tasks;

public sealed class TasksMigrationPostgreSqlTests
{
    private sealed class FailingParticipant(TasksEventCommitParticipant inner) : IEventLogCommitParticipant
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
    public async Task Up_and_down_keep_tasks_routines_and_routine_targets()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"tasks_test_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();

            var family = Guid.NewGuid();
            var task = Guid.NewGuid();
            var routine = Guid.NewGuid();
            var member = Guid.NewGuid();
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_tasks
                    (id, family_id, title, task_schedule_kind, color, status, created_at_utc)
                VALUES ('{task}', '{family}', 'Synthetic task', 'None', '#3B82F6', 'Pending', now());
                INSERT INTO public.routines
                    (id, family_id, name, scope, kind, color, schedule_frequency, schedule_days_of_week,
                     schedule_days_of_month, "Status", "CreatedAtUtc")
                VALUES ('{routine}', '{family}', 'Synthetic routine', 'Members', 'Cue', '#3B82F6', 'Daily', '', '', 0, '2026-11-05T10:00:00Z');
                INSERT INTO public.routine_target_members (routine_id, member_id) VALUES ('{routine}', '{member}');
                """);

            await using var module = new TasksDbContext(TasksTestOptions.For(connectionString));
            await module.Database.MigrateAsync();
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.household_tasks")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.routines")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.routine_target_members")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.\"__EFMigrationsHistory\"")).Should().Be(module.Database.GetMigrations().Count());
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.routines WHERE shown_from = '2026-11-05' AND past_periods = '[]'"))
                .Should().Be(1, "an existing routine counts from the day on which it was created");
            (await module.Set<Routine>().AsNoTracking().Include("_targetMembers").SingleAsync())
                .TargetMemberIds.Should().ContainSingle(id => id.Value == member);

            await module.GetService<IMigrator>().MigrateAsync("0");
            (await CountAsync(connectionString, "SELECT count(*) FROM public.household_tasks")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.routines")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.routine_target_members")).Should().Be(1);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    [Fact]
    public async Task Module_row_and_core_event_log_commit_or_roll_back_together()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"tasks_atomic_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();
            await using (var module = new TasksDbContext(TasksTestOptions.For(connectionString)))
                await module.Database.MigrateAsync();

            await WriteTaskAsync(connectionString, false);
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.household_tasks")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'HouseholdTask'")).Should().Be(1);

            var write = () => WriteTaskAsync(connectionString, true);
            await write.Should().ThrowAsync<InvalidOperationException>();
            (await CountAsync(connectionString, "SELECT count(*) FROM tasks.household_tasks")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'HouseholdTask'")).Should().Be(1);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task WriteTaskAsync(string connectionString, bool fail)
    {
        await using var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options);
        await using var module = new TasksDbContext(TasksTestOptions.For(connectionString));
        var task = HouseholdTask.Create(TaskId.New(), FamilyId.New(), TaskTitle.Create("Synthetic task"), null,
            TaskSchedule.NoSchedule(), HexColor.From("#3B82F6"), DateTime.UtcNow);
        module.Set<HouseholdTask>().Add(task);
        var participant = new TasksEventCommitParticipant(module);
        IEventLogCommitParticipant selected = fail ? new FailingParticipant(participant) : participant;
        await new EventLogWriter(core, participants: [selected]).WriteAsync([task]);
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

internal static class TasksTestOptions
{
    public static DbContextOptions<TasksDbContext> For(string connectionString)
    {
        var builder = new DbContextOptionsBuilder<TasksDbContext>();
        TasksPersistence.Configure(builder, connectionString);
        return builder.Options;
    }
}
