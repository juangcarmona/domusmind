using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Api.Tests.Languages;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Family.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Api.Tests.Family;

public sealed class FamilyMigrationPostgreSqlTests
{
    private sealed class FailingParticipant(FamilyEventCommitParticipant inner) : IEventLogCommitParticipant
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
    public async Task Up_and_down_keep_families_and_members()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"family_test_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();

            var family = Guid.NewGuid();
            var member = Guid.NewGuid();
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.families (id, name, primary_language_code, created_at_utc)
                VALUES ('{family}', 'Synthetic household', 'en', now());
                INSERT INTO public.family_members (id, family_id, name, role, is_manager, joined_at_utc)
                VALUES ('{member}', '{family}', 'Synthetic adult', 'Adult', true, now());
                """);

            await using var module = new FamilyDbContext(FamilyPersistence.Options(connectionString));
            await module.Database.MigrateAsync();
            (await CountAsync(connectionString, "SELECT count(*) FROM family.families")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM family.family_members")).Should().Be(1);
            (await module.Database.GetAppliedMigrationsAsync()).Should().Equal(module.Database.GetMigrations());
            var upgraded = await module.Families.AsNoTracking().Include(x => x.Members).SingleAsync();
            upgraded.Members.Should().ContainSingle(x => x.Id.Value == member);
            upgraded.IconPng.Should().BeNull();

            await module.GetService<IMigrator>().MigrateAsync("0");
            (await CountAsync(connectionString, "SELECT count(*) FROM public.families")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.family_members")).Should().Be(1);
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
        var name = $"family_atomic_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;

        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();
            await using (var module = new FamilyDbContext(FamilyPersistence.Options(connectionString)))
                await module.Database.MigrateAsync();

            await WriteFamilyAsync(connectionString, false);
            (await CountAsync(connectionString, "SELECT count(*) FROM family.families")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'Family'")).Should().Be(1);

            var write = () => WriteFamilyAsync(connectionString, true);
            await write.Should().ThrowAsync<InvalidOperationException>();
            (await CountAsync(connectionString, "SELECT count(*) FROM family.families")).Should().Be(1);
            (await CountAsync(connectionString, "SELECT count(*) FROM public.event_log WHERE \"AggregateType\" = 'Family'")).Should().Be(1);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task WriteFamilyAsync(string connectionString, bool fail)
    {
        await using var core = new DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options);
        await using var module = new FamilyDbContext(FamilyPersistence.Options(connectionString));
        var family = FamilyAggregate.Create(DomusMind.Domain.Family.FamilyId.New(),
            FamilyName.Create("Synthetic household"), "en", DateTime.UtcNow);
        module.Families.Add(family);
        var participant = new FamilyEventCommitParticipant(module);
        IEventLogCommitParticipant selected = fail ? new FailingParticipant(participant) : participant;
        await new EventLogWriter(core, participants: [selected]).WriteAsync([family]);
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
