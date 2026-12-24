namespace DomusMind.ArchitectureTests;

internal static class RepositoryPaths
{
    public static string Root { get; } = FindRoot();

    public static string Backend => Path.Combine(Root, "src", "backend");

    /// <summary>Checked-in architecture data: module baseline and suppression register.</summary>
    public static string ArchitectureData => Path.Combine(Root, "architecture");

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DomusMind.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("DomusMind.slnx not found above the test output.");
    }

    public static IEnumerable<string> SourceFiles(string root) =>
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    /// <summary>Backend and module projects (every csproj under src/backend).</summary>
    public static IEnumerable<string> BackendProjects() =>
        Directory.EnumerateFiles(Backend, "*.csproj", SearchOption.AllDirectories);
}
