using DomusMind.Agents.Host.Skills;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>The store's behaviour on a real PostgreSQL agents database: proposals, digests, lifecycle, the active pointer and seeding.</summary>
public sealed class SkillStoreTests(AgentsDatabase database) : IClassFixture<AgentsDatabase>
{
    private static readonly Actor Agent = new("agent", "owl");
    private static readonly Actor Operator = new("operator", "operator");

    private static string Name() => $"agent-{Guid.NewGuid():N}"[..18];

    private static string Sha(string text) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));

    /// <summary>A host whose seed folder holds one skill with the given first text.</summary>
    private async Task<(SkillStoreHost Host, string Skill)> SeededAsync(string text = "# First version\n\nAnswer briefly.")
    {
        var skill = Name();
        var host = await SkillStoreHost.StartAsync(database, ($"{skill}/v1.md", text));
        (await host.Seeder.SeedAsync()).Seeded.Should().Contain(skill);
        return (host, skill);
    }

    [Fact]
    public async Task A_proposal_is_stored_inactive_with_a_digest_the_store_computed_and_its_provenance()
    {
        var (host, skill) = await SeededAsync();
        await using var _ = host;
        const string text = "# Second version\n\nAnswer briefly and name the source.";

        var outcome = await host.Store.ProposeAsync(skill, SkillFormats.Markdown, text, "Name the source.", Agent);

        outcome.Stored.Should().BeTrue();
        var version = outcome.Version!;
        version.State.Should().Be(SkillStates.Proposed);
        version.Number.Should().Be(2);
        version.Sha256.Should().Be(Sha(text));
        version.ProposerKind.Should().Be("agent");
        version.ProposerId.Should().Be("owl");
        (await host.Store.GetActiveAsync(skill)).Number.Should().Be(1, "proposing never changes the active version");
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_events WHERE version_id = @v", ("v", version.Id))).Should().Be(1);
    }

    [Theory]
    [InlineData(SkillFormats.Json, """{"broken": """, SkillRefusals.InvalidJson)]
    [InlineData(SkillFormats.Yaml, "a: [b", SkillRefusals.InvalidYaml)]
    [InlineData(SkillFormats.Markdown, "binary\0text", SkillRefusals.Binary)]
    [InlineData("exe", "x", SkillRefusals.UnknownFormat)]
    public async Task A_text_that_does_not_validate_leaves_no_version(string format, string content, string code)
    {
        var (host, skill) = await SeededAsync();
        await using var _ = host;

        var outcome = await host.Store.ProposeAsync(skill, format, content, "bad", Agent);

        outcome.Stored.Should().BeFalse();
        outcome.Refusal.Should().Be(code);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s", ("s", skill))).Should().Be(1);
    }

    [Fact]
    public async Task An_oversize_text_and_an_unknown_skill_leave_no_version()
    {
        var (host, skill) = await SeededAsync();
        await using var _ = host;

        var big = await host.Store.ProposeAsync(skill, SkillFormats.Markdown, new string('x', SkillLimits.MaxContentChars + 1), "big", Agent);
        var unknown = await host.Store.ProposeAsync("no-such-skill", SkillFormats.Markdown, "# Text", "none", Agent);
        var badName = await host.Store.ProposeAsync("../etc", SkillFormats.Markdown, "# Text", "path", Agent);

        big.Refusal.Should().Be(SkillRefusals.TooLarge);
        unknown.Refusal.Should().Be(SkillRefusals.UnknownSkill);
        badName.Refusal.Should().Be(SkillRefusals.InvalidName);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s", ("s", skill))).Should().Be(1);
    }

    [Fact]
    public async Task Seeding_stores_the_newest_repository_file_as_active_version_one_and_is_idempotent()
    {
        var skill = Name();
        await using var host = await SkillStoreHost.StartAsync(database,
            ($"{skill}/v1.md", "# Old"), ($"{skill}/v2.md", "# Newest text"));

        var first = await host.Seeder.SeedAsync();
        var second = await host.Seeder.SeedAsync();

        first.Seeded.Should().Contain(skill);
        second.Seeded.Should().NotContain(skill);
        second.Unchanged.Should().Contain(skill);
        var active = await host.Store.GetActiveAsync(skill);
        active.Number.Should().Be(1);
        active.Content.Should().Be("# Newest text");
        active.State.Should().Be(SkillStates.Active);
        active.ProposerKind.Should().Be("repository");
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s", ("s", skill))).Should().Be(1);
    }

    [Fact]
    public async Task A_repository_file_that_differs_from_the_stored_first_version_is_reported_and_not_applied()
    {
        var (host, skill) = await SeededAsync("# Stored first version");
        await using var _ = host;
        await File.WriteAllTextAsync(Path.Combine(host.SkillsRoot, skill, "v1.md"), "# Edited in the repository");

        var report = await host.Seeder.SeedAsync();

        report.NotApplied.Should().ContainSingle(c => c.Skill == skill);
        report.Seeded.Should().NotContain(skill);
        (await host.Store.GetActiveAsync(skill)).Content.Should().Be("# Stored first version");
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s", ("s", skill))).Should().Be(1);
    }

    [Fact]
    public async Task A_seed_file_that_does_not_validate_is_not_stored_and_is_reported()
    {
        var skill = Name();
        await using var host = await SkillStoreHost.StartAsync(database, ($"{skill}/v1.md", "---\nname: [broken\n---\n# Text"));

        var report = await host.Seeder.SeedAsync();

        report.Seeded.Should().NotContain(skill);
        report.NotApplied.Should().ContainSingle(c => c.Skill == skill).Which.Reason.Should().Be(SkillRefusals.InvalidFrontMatter);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skills WHERE name = @s", ("s", skill))).Should().Be(0);
    }

    [Fact]
    public async Task Activating_a_version_retires_the_previous_one_moves_the_pointer_and_keeps_one_active()
    {
        var (host, skill) = await SeededAsync();
        await using var _ = host;
        var proposed = (await host.Store.ProposeAsync(skill, SkillFormats.Markdown, "# Second", "second", Agent)).Version!;

        var active = await host.Store.TransitionAsync(proposed.Id, proposed.Sha256, SkillStates.Active, Operator);

        active.State.Should().Be(SkillStates.Active);
        (await host.Store.GetActiveAsync(skill)).Id.Should().Be(proposed.Id);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_versions WHERE skill = @s AND state = 'ACTIVE'", ("s", skill))).Should().Be(1);
        (await host.ScalarAsync<string>("SELECT state FROM skill_versions WHERE skill = @s AND number = 1", ("s", skill))).Should().Be(SkillStates.Retired);
        (await host.ScalarAsync<Guid>("SELECT active_version_id FROM skills WHERE name = @s", ("s", skill))).Should().Be(proposed.Id);
        (await host.ScalarAsync<long>("SELECT count(*) FROM skill_events WHERE version_id = @v AND to_state = 'ACTIVE' AND actor_kind = 'operator'", ("v", proposed.Id))).Should().Be(1);
    }

    [Fact]
    public async Task The_guard_refuses_a_wrong_digest_an_unknown_version_and_a_move_outside_the_lifecycle()
    {
        var (host, skill) = await SeededAsync();
        await using var _ = host;
        var proposed = (await host.Store.ProposeAsync(skill, SkillFormats.Markdown, "# Second", "second", Agent)).Version!;

        var wrong = await Assert.ThrowsAsync<SkillTransitionException>(() => host.Store.TransitionAsync(proposed.Id, new string('0', 64), SkillStates.Active, Operator));
        var unknown = await Assert.ThrowsAsync<SkillTransitionException>(() => host.Store.TransitionAsync(Guid.NewGuid(), proposed.Sha256, SkillStates.Active, Operator));
        await host.Store.TransitionAsync(proposed.Id, proposed.Sha256, SkillStates.Rejected, Operator);
        var illegal = await Assert.ThrowsAsync<SkillTransitionException>(() => host.Store.TransitionAsync(proposed.Id, proposed.Sha256, SkillStates.Active, Operator));

        wrong.Code.Should().Be(SkillTransitionCodes.DigestMismatch);
        unknown.Code.Should().Be(SkillTransitionCodes.UnknownVersion);
        illegal.Code.Should().Be(SkillTransitionCodes.IllegalMove);
        (await host.Store.GetActiveAsync(skill)).Number.Should().Be(1);
    }

    [Fact]
    public async Task A_skill_without_an_active_version_is_unavailable()
    {
        await using var host = await SkillStoreHost.StartAsync(database);

        await Assert.ThrowsAsync<SkillUnavailableException>(() => host.Store.GetActiveAsync("nobody-" + Guid.NewGuid().ToString("N")[..8]));
        await Assert.ThrowsAsync<SkillUnavailableException>(() => host.Store.GetActiveAsync("../escape"));
    }

    [Fact]
    public async Task The_shipped_skill_files_seed_owl_and_beaver_and_the_scan_sees_them()
    {
        await using var host = await SkillStoreHost.StartAsync(database);
        var root = Path.Combine(AppContext.BaseDirectory, "skills");
        Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories).Count().Should().BeGreaterThanOrEqualTo(3, "a scan over zero files would pass vacuously");
        await using var seeded = await SkillStoreHost.StartAsync(database);

        await seeded.Seeder.SeedAsync();

        (await seeded.Store.GetActiveAsync("owl")).Content.Should().Contain("Owl, version 2");
        (await seeded.Store.GetActiveAsync("beaver")).Content.Should().Contain("Beaver");
    }
}
