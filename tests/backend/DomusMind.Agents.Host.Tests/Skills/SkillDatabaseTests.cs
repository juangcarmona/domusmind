using DomusMind.Agents.Host.Persistence;
using DomusMind.Agents.Host.Skills;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>The database itself keeps versions immutable, allows one active version and checks the digest (ADR-0022 decision 9).</summary>
public sealed class SkillDatabaseTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private const string InsertVersion = """
        INSERT INTO skill_versions (id, skill, number, format, content, sha256, summary, proposer_kind, proposer_id, created_at, state)
        VALUES (@id, @skill, @number, 'markdown', @content, @sha, 'test', 'agent', 'owl', now(), @state)
        """;

    private static string Sha(string text) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));

    private async Task<(SkillStoreHost Host, string Skill, Guid Version)> OneVersionAsync(string state = "PROPOSED", string text = "# Version text")
    {
        var host = await SkillStoreHost.StartAsync(database);
        var skill = $"skill-{Guid.NewGuid():N}"[..20];
        var id = Guid.NewGuid();
        await host.ExecuteAsync("INSERT INTO skills (name) VALUES (@n)", ("n", skill));
        await host.ExecuteAsync(InsertVersion, ("id", id), ("skill", skill), ("number", 1), ("content", text), ("sha", Sha(text)), ("state", state));
        return (host, skill, id);
    }

    private static async Task<PostgresException> RefusedAsync(Task task)
    {
        var thrown = await Assert.ThrowsAnyAsync<PostgresException>(() => task);
        return thrown;
    }

    [Fact]
    public async Task The_migration_creates_the_skill_tables_and_the_model_has_no_pending_changes()
    {
        await using var host = await SkillStoreHost.StartAsync(database);
        await using var scope = host.Scope();

        scope.ServiceProvider.GetRequiredService<AgentsDbContext>().Database.HasPendingModelChanges().Should().BeFalse();
        foreach (var table in new[] { "skills", "skill_versions", "skill_events", "skill_evaluations" })
            (await host.ScalarAsync<long>("SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public' AND table_name = @t", ("t", table)))
                .Should().Be(1, $"table {table} must exist");
    }

    [Fact]
    public async Task The_database_refuses_to_update_content_digest_or_provenance_of_a_version()
    {
        var (host, _, id) = await OneVersionAsync();
        await using var _host = host;

        foreach (var column in new[] { "content = 'changed'", "sha256 = repeat('a', 64)", "proposer_id = 'someone-else'", "number = 9", "skill = 'other'", "format = 'json'", "summary = 'changed'" })
        {
            var refused = await RefusedAsync(host.ExecuteAsync($"UPDATE skill_versions SET {column} WHERE id = @id", ("id", id)));
            refused.MessageText.Should().Contain("immutable", $"updating {column} must be refused by the immutability trigger");
        }

        (await host.ScalarAsync<string>("SELECT content FROM skill_versions WHERE id = @id", ("id", id))).Should().Be("# Version text");
    }

    [Fact]
    public async Task The_database_refuses_to_delete_a_version_or_an_event()
    {
        var (host, _, id) = await OneVersionAsync();
        await using var _host = host;
        await host.ExecuteAsync(
            "INSERT INTO skill_events (id, version_id, from_state, to_state, actor_kind, actor_id, at, sha256) VALUES (@e, @v, NULL, 'PROPOSED', 'agent', 'owl', now(), @sha)",
            ("e", Guid.NewGuid()), ("v", id), ("sha", Sha("# Version text")));

        (await RefusedAsync(host.ExecuteAsync("DELETE FROM skill_versions WHERE id = @id", ("id", id)))).MessageText.Should().Contain("immutable");
        (await RefusedAsync(host.ExecuteAsync("DELETE FROM skill_events WHERE version_id = @id", ("id", id)))).MessageText.Should().Contain("append-only");
        (await RefusedAsync(host.ExecuteAsync("UPDATE skill_events SET actor_id = 'x' WHERE version_id = @id", ("id", id)))).MessageText.Should().Contain("append-only");
    }

    [Fact]
    public async Task The_database_moves_the_state_only_along_the_lifecycle()
    {
        var (host, _, id) = await OneVersionAsync(state: "REJECTED");
        await using var _host = host;

        var refused = await RefusedAsync(host.ExecuteAsync("UPDATE skill_versions SET state = 'ACTIVE' WHERE id = @id", ("id", id)));

        refused.MessageText.Should().Contain("lifecycle");
        (await host.ScalarAsync<string>("SELECT state FROM skill_versions WHERE id = @id", ("id", id))).Should().Be("REJECTED");
    }

    [Fact]
    public async Task The_database_allows_a_legal_state_move()
    {
        var (host, _, id) = await OneVersionAsync();
        await using var _host = host;

        (await host.ExecuteAsync("UPDATE skill_versions SET state = 'WAITING' WHERE id = @id", ("id", id))).Should().Be(1);
    }

    [Fact]
    public async Task The_database_allows_one_active_version_per_skill()
    {
        var (host, skill, first) = await OneVersionAsync(state: "ACTIVE", text: "# First");
        await using var _host = host;
        var second = Guid.NewGuid();
        await host.ExecuteAsync(InsertVersion, ("id", second), ("skill", skill), ("number", 2), ("content", "# Second"), ("sha", Sha("# Second")), ("state", "PROPOSED"));

        var refused = await RefusedAsync(host.ExecuteAsync("UPDATE skill_versions SET state = 'ACTIVE' WHERE id = @id", ("id", second)));

        refused.SqlState.Should().Be("23505");
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s AND state = 'ACTIVE'", ("s", skill))).Should().Be(1);
        first.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task The_database_refuses_a_digest_that_is_not_the_digest_of_the_content_and_an_oversize_content()
    {
        await using var host = await SkillStoreHost.StartAsync(database);
        var skill = $"skill-{Guid.NewGuid():N}"[..20];
        await host.ExecuteAsync("INSERT INTO skills (name) VALUES (@n)", ("n", skill));

        var wrongDigest = await RefusedAsync(host.ExecuteAsync(InsertVersion,
            ("id", Guid.NewGuid()), ("skill", skill), ("number", 1), ("content", "# Text"), ("sha", new string('0', 64)), ("state", "PROPOSED")));
        var big = new string('a', SkillLimits.MaxContentChars + 1);
        var tooBig = await RefusedAsync(host.ExecuteAsync(InsertVersion,
            ("id", Guid.NewGuid()), ("skill", skill), ("number", 2), ("content", big), ("sha", Sha(big)), ("state", "PROPOSED")));

        wrongDigest.SqlState.Should().Be("23514");
        tooBig.SqlState.Should().Be("23514");
    }
}
