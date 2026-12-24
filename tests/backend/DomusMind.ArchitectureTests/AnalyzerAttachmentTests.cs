using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

public sealed class AnalyzerAttachmentTests
{
    private const string AnalyzerProject = "DomusMind.ArchitectureAnalyzers";

    private static IEnumerable<string> BuildFiles(params string[] patterns) =>
        patterns.SelectMany(p => Directory.EnumerateFiles(RepositoryPaths.Root, p, SearchOption.AllDirectories))
            .Where(f => !RepositoryPaths.IsExcluded(f));

    [Fact]
    public void A_shared_Directory_Build_props_attaches_the_analyzers()
    {
        var props = Path.Combine(RepositoryPaths.Root, "Directory.Build.props");
        File.Exists(props).Should().BeTrue("one shared file attaches the analyzers to every project (ADR-0024)");

        var text = File.ReadAllText(props);
        text.Should().Contain(AnalyzerProject);
        text.Should().Contain("OutputItemType=\"Analyzer\"");
        Regex.IsMatch(text, @"<RunAnalyzers(DuringBuild)?\s*>\s*false", RegexOptions.IgnoreCase).Should().BeFalse();
    }

    [Fact]
    public void No_other_Directory_Build_file_can_detach_the_root_one()
    {
        // A nested Directory.Build.props stops MSBuild from importing the root file; a .targets file can remove items.
        var offenders = BuildFiles("Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props")
            .Where(f => !f.Equals(Path.Combine(RepositoryPaths.Root, "Directory.Build.props"), StringComparison.Ordinal)
                     && !Path.GetFileName(f).Equals("Directory.Packages.props", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(RepositoryPaths.Root, f))
            .ToArray();

        offenders.Should().BeEmpty("only the root Directory.Build.props may exist, so no project can lose the analyzers");
    }

    [Fact]
    public void No_project_or_build_file_opts_out_of_or_removes_the_analyzers()
    {
        var removal = new Regex(@"<(Analyzer|ProjectReference)\s+(Remove|Update)\s*=|DomusMindAnalyzersAttached|<RunAnalyzers(DuringBuild)?\s*>\s*false", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        var offenders = BuildFiles("*.csproj", "*.props", "*.targets")
            .Where(f => !Path.GetFileNameWithoutExtension(f).Equals(AnalyzerProject, StringComparison.Ordinal)
                     && !f.Equals(Path.Combine(RepositoryPaths.Root, "Directory.Build.props"), StringComparison.Ordinal))
            .Where(f => removal.IsMatch(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(RepositoryPaths.Root, f))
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
