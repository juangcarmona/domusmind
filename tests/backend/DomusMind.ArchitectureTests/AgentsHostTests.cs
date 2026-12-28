using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>The agents host (ADR-0017, ADR-0022): a separate program that knows the core only through its wire contracts.</summary>
public sealed class AgentsHostTests
{
    private const string Host = "DomusMind.Agents.Host";
    private static string HostDir => Path.Combine(RepositoryPaths.Backend, Host);

    private static string[] ProjectReferences(string csproj) =>
        XDocument.Load(csproj).Descendants()
            .Where(e => e.Name.LocalName == "ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/')))
            .ToArray();

    [Fact]
    public void The_scans_see_the_projects_and_the_host_sources()
    {
        RepositoryPaths.BackendProjects().Count().Should().BeGreaterThan(10, "a scan over zero projects would pass vacuously");
        RepositoryPaths.SourceFiles(HostDir).Count().Should().BeGreaterThan(3);
        RepositoryPaths.BackendProjects().Select(Path.GetFileNameWithoutExtension)
            .Should().Contain([Host, "DomusMind.ServiceDefaults", "DomusMind.Agents.Contracts"]);
    }

    [Fact]
    public void The_host_references_only_the_agent_contracts_and_the_service_defaults()
    {
        var references = ProjectReferences(Path.Combine(HostDir, Host + ".csproj"));

        references.Should().BeEquivalentTo("DomusMind.Agents.Contracts", "DomusMind.ServiceDefaults");
    }

    [Fact]
    public void The_service_defaults_and_the_agent_contracts_reference_no_project()
    {
        ProjectReferences(Path.Combine(RepositoryPaths.Backend, "DomusMind.ServiceDefaults", "DomusMind.ServiceDefaults.csproj")).Should().BeEmpty();
        ProjectReferences(Path.Combine(RepositoryPaths.Backend, "DomusMind.Agents.Contracts", "DomusMind.Agents.Contracts.csproj")).Should().BeEmpty();
    }

    [Fact]
    public void No_other_project_references_the_host_and_the_solution_lists_both_new_projects()
    {
        var referencing = RepositoryPaths.BackendProjects()
            .Where(p => ProjectReferences(p).Contains(Host)).Select(Path.GetFileNameWithoutExtension).ToArray();
        referencing.Should().BeEmpty("the core never depends on the host (ADR-0022)");

        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));
        solution.Should().Contain(Host + "/" + Host + ".csproj").And.Contain("DomusMind.ServiceDefaults/DomusMind.ServiceDefaults.csproj");
    }

    [Fact]
    public void The_host_has_no_database_other_than_its_own_and_never_names_the_core_database()
    {
        var sources = string.Join("\n", RepositoryPaths.SourceFiles(HostDir).Select(File.ReadAllText));

        sources.Should().Contain("GetConnectionString(\"agents\")");
        sources.Should().NotContain("\"domusmind\"").And.NotContain("platform.work_items");
    }

    [Fact]
    public void The_first_skill_is_a_file_in_the_host_and_is_copied_to_the_output()
    {
        File.Exists(Path.Combine(HostDir, "skills", "owl", "v1.md")).Should().BeTrue();
        File.ReadAllText(Path.Combine(HostDir, Host + ".csproj")).Should().Contain("skills");
    }

    [Fact]
    public void Owl_has_a_second_skill_version_and_Beaver_a_first_one_as_repository_files()
    {
        var skills = Path.Combine(HostDir, "skills");
        File.Exists(Path.Combine(skills, "owl", "v1.md")).Should().BeTrue("the first version stays as history");
        var owl = File.ReadAllText(Path.Combine(skills, "owl", "v3.md"));
        var beaver = File.ReadAllText(Path.Combine(skills, "beaver", "v1.md"));

        owl.Should().Contain("ask_specialist").And.Contain("read_specialist_result").And.Contain("missing");
        beaver.Should().Contain("search_knowledge");
        foreach (var skill in new[] { owl, beaver })
            skill.Split('\n').Length.Should().BeLessThan(60, "a skill is short");
    }

    [Fact]
    public void The_host_builds_tools_only_from_the_claim_and_names_no_household_type()
    {
        var sources = string.Join("\n", RepositoryPaths.SourceFiles(HostDir).Select(File.ReadAllText));

        sources.Should().Contain("AllowedTools");
        sources.Should().NotContain("DomusMind.Modules.").And.NotContain("DomusMind.Domain");
    }
}
