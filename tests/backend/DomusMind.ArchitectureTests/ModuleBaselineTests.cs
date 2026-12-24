namespace DomusMind.ArchitectureTests;

public sealed class ModuleBaselineTests
{
    private static string BaselinePath => Path.Combine(RepositoryPaths.ArchitectureData, "modules-not-yet-moved.txt");

    private static string[] Baseline() => File.ReadAllLines(BaselinePath)
        .Select(l => l.Trim())
        .Where(l => l.Length > 0 && !l.StartsWith('#'))
        .ToArray();

    /// <summary>Feature folders that still live in DomusMind.Application (not yet in their own module assembly).</summary>
    private static string[] CurrentUnmoved()
    {
        var features = Path.Combine(RepositoryPaths.Backend, "DomusMind.Application", "Features");
        return Directory.GetDirectories(features).Select(d => Path.GetFileName(d)!).OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }

    [Fact]
    public void Baseline_file_is_checked_in()
    {
        File.Exists(BaselinePath).Should().BeTrue("architecture/modules-not-yet-moved.txt records the modules not yet moved (ADR-0024)");
    }

    [Fact]
    public void Baseline_equals_the_feature_folders_still_in_Application()
    {
        var baseline = Baseline();
        var current = CurrentUnmoved();

        current.Except(baseline).Should().BeEmpty("a new feature folder must be a module assembly, not added to the unmoved list");
        baseline.Except(current).Should().BeEmpty("a module that moved must be removed from the baseline in the same change");
    }
}
