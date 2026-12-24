namespace DomusMind.ArchitectureTests;

public sealed class AnalyzerAttachmentTests
{
    private const string AnalyzerProject = "DomusMind.ArchitectureAnalyzers";

    [Fact]
    public void A_shared_Directory_Build_props_attaches_the_analyzers()
    {
        var props = Path.Combine(RepositoryPaths.Root, "Directory.Build.props");
        File.Exists(props).Should().BeTrue("one shared file attaches the analyzers to every project (ADR-0024)");

        var text = File.ReadAllText(props);
        text.Should().Contain(AnalyzerProject);
        text.Should().Contain("OutputItemType=\"Analyzer\"");
    }

    [Fact]
    public void No_backend_project_opts_out_of_the_analyzers_except_the_analyzer_project()
    {
        var offenders = RepositoryPaths.BackendProjects()
            .Where(p => !Path.GetFileNameWithoutExtension(p).Equals(AnalyzerProject, StringComparison.Ordinal))
            .Where(p => File.ReadAllText(p).Contains("DomusMindAnalyzersAttached", StringComparison.Ordinal))
            .Select(p => Path.GetRelativePath(RepositoryPaths.Root, p))
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void Module_projects_inherit_the_analyzers()
    {
        // Vacuous until a module assembly exists (DomusMind.Modules.*); then each must carry no opt-out.
        var modules = RepositoryPaths.BackendProjects()
            .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith("DomusMind.Modules.", StringComparison.Ordinal));

        foreach (var module in modules)
        {
            File.ReadAllText(module).Should().NotContain("DomusMindAnalyzersAttached");
        }

        File.Exists(Path.Combine(RepositoryPaths.Root, "Directory.Build.props")).Should().BeTrue();
    }
}
