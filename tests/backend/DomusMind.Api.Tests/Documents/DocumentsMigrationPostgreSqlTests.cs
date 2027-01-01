using DomusMind.Api.Tests.Languages;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Documents.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Api.Tests.Documents;

public sealed class DocumentsMigrationPostgreSqlTests
{
    [Fact]
    public async Task Up_and_Down_preserve_documents_rows_and_move_all_six_tables()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"documents_test_{Guid.NewGuid():N}";
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        try
        {
            await using (var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(connectionString).Options))
                await core.Database.MigrateAsync();

            var documentId = Guid.NewGuid();
            var familyId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var fileId = Guid.NewGuid();
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_documents
                    (id, family_id, owner_id, title, provenance, creation_request_id, version, updated_at_utc)
                VALUES ('{documentId}', '{familyId}', '{ownerId}', 'Synthetic', 'test',
                    '{Guid.NewGuid()}', 1, CURRENT_TIMESTAMP)
                """);
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_document_grants (document_id, member_id)
                VALUES ('{documentId}', '{Guid.NewGuid()}')
                """);
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_document_revisions
                    (id, document_id, request_id, number, length, digest, created_at_utc)
                VALUES ('{fileId}', '{documentId}', '{Guid.NewGuid()}', 1, 10, 'synthetic', CURRENT_TIMESTAMP)
                """);
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_document_content_index
                    (document_id, family_id, file_id, file_revision, profile, text_digest,
                     source_revision, state, line_pages)
                VALUES ('{documentId}', '{familyId}', '{fileId}', 1, 'test', 'synthetic',
                    'synthetic', 'disabled', ARRAY[1])
                """);
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_document_index_work
                    (document_id, family_id, file_id, state, next_attempt_at_utc)
                VALUES ('{documentId}', '{familyId}', '{fileId}', 'pending', CURRENT_TIMESTAMP)
                """);
            await ExecuteAsync(connectionString, $"""
                INSERT INTO public.household_document_synopses
                    ("FileId", "DocumentId", "FamilyId", "FileRevision", "State", "Source",
                     "Version", "Attempts", "NextAttemptAtUtc")
                VALUES ('{fileId}', '{documentId}', '{familyId}', 1, 'pending', 'test',
                    1, 0, CURRENT_TIMESTAMP)
                ON CONFLICT ("FileId") DO NOTHING
                """);

            await using var module = Module(connectionString);
            await module.Database.MigrateAsync();
            foreach (var table in Tables)
            {
                (await ScalarAsync<string>(connectionString, $"SELECT to_regclass('documents.{table}')::text"))
                    .Should().NotBeNull();
                (await ScalarAsync<string>(connectionString, $"SELECT to_regclass('public.{table}')::text"))
                    .Should().BeNull();
                (await ScalarAsync<long>(connectionString, $"SELECT count(*) FROM documents.{table}"))
                    .Should().Be(1);
            }
            (await ScalarAsync<string>(connectionString,
                "SELECT to_regclass('documents.\"__EFMigrationsHistory\"')::text")).Should().NotBeNull();

            await module.GetService<IMigrator>().MigrateAsync("0");
            foreach (var table in Tables)
            {
                (await ScalarAsync<string>(connectionString, $"SELECT to_regclass('public.{table}')::text"))
                    .Should().NotBeNull();
                (await ScalarAsync<long>(connectionString, $"SELECT count(*) FROM public.{table}"))
                    .Should().Be(1);
            }
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static DocumentsDbContext Module(string connection) => new(
        new DbContextOptionsBuilder<DocumentsDbContext>().UseNpgsql(connection,
            postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", DocumentsDbContext.Schema)).Options);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<T?> ScalarAsync<T>(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)Convert.ChangeType(value, typeof(T));
    }

    private static readonly string[] Tables =
    [
        "household_documents", "household_document_grants", "household_document_revisions",
        "household_document_content_index", "household_document_index_work", "household_document_synopses",
    ];
}
