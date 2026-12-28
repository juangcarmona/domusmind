namespace DomusMind.ArchitectureTests;

/// <summary>ADR-0022 decision 9: skills live in the agents database; the host has one way to read them and the store owns every write.</summary>
public sealed class SkillStoreArchitectureTests
{
    private static string HostDir => Path.Combine(RepositoryPaths.Backend, "DomusMind.Agents.Host");

    private static string[] HostSources() => [.. RepositoryPaths.SourceFiles(HostDir)];

    private static string Read(string path) => File.ReadAllText(path);

    private static bool Under(string path, string folder) =>
        Path.GetRelativePath(HostDir, path).Replace('\\', '/').StartsWith(folder + "/", StringComparison.Ordinal);

    [Fact]
    public void The_scans_see_the_host_sources_the_skill_folder_and_the_migrations()
    {
        var sources = HostSources();
        sources.Length.Should().BeGreaterThan(8);
        sources.Count(s => Under(s, "Skills")).Should().BeGreaterThanOrEqualTo(5, "a scan over zero skill files would pass vacuously");
        sources.Count(s => Under(s, "Persistence/Migrations")).Should().BeGreaterThanOrEqualTo(3);
    }

    [Fact]
    public void The_file_based_SkillFiles_reader_is_gone_and_the_runner_reads_skills_through_the_store()
    {
        var sources = HostSources();

        sources.Should().NotContain(s => Path.GetFileName(s) == "SkillFiles.cs");
        string.Join("\n", sources.Select(Read)).Should().NotContain("SkillFiles");
        Read(sources.Single(s => Path.GetFileName(s) == "AgentRunner.cs")).Should().Contain("SkillStore").And.Contain("GetActiveAsync");
    }

    [Fact]
    public void Only_the_skills_folder_touches_the_skill_tables_and_the_runner_and_tools_never_write_them()
    {
        var offenders = HostSources()
            .Where(s => !Under(s, "Skills") && !Under(s, "Persistence"))
            .Where(s => Read(s) is var text && (text.Contains("SkillVersions") || text.Contains("skill_versions") || text.Contains("ProposeAsync") || text.Contains("TransitionAsync")))
            .Select(Path.GetFileName)
            .ToArray();

        offenders.Should().BeEmpty("the store is the only writer of skill versions");
        HostSources().Count(s => !Under(s, "Skills") && !Under(s, "Persistence")).Should().BeGreaterThan(3);
    }

    [Fact]
    public void The_skill_migration_installs_the_immutability_lifecycle_and_digest_rules_in_the_database()
    {
        var migrations = Directory.EnumerateFiles(Path.Combine(HostDir, "Persistence", "Migrations"), "*.cs")
            .Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal) && !f.EndsWith("Snapshot.cs", StringComparison.Ordinal))
            .Select(Read).ToArray();
        migrations.Length.Should().BeGreaterThanOrEqualTo(2);
        var text = string.Join("\n", migrations);

        text.Should().Contain("skill_versions").And.Contain("skill_events").And.Contain("CREATE TRIGGER");
        text.Should().Contain("immutable").And.Contain("lifecycle").And.Contain("append-only");
        text.Should().Contain("ux_skill_versions_one_active");
    }

    [Fact]
    public void The_skill_files_are_shipped_with_the_host_for_seeding_only()
    {
        Read(Path.Combine(HostDir, "DomusMind.Agents.Host.csproj")).Should().Contain("skills");
        Directory.EnumerateFiles(Path.Combine(HostDir, "skills"), "*.md", SearchOption.AllDirectories).Count().Should().BeGreaterThanOrEqualTo(3);
        string.Join("\n", HostSources().Where(s => !Under(s, "Skills")).Select(Read)).Should().NotContain("ReadAllText",
            "outside the seeder no host code reads skill text from a file");
    }
}
