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
        Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Where(f => !IsExcluded(f));

    /// <summary>Backend and module projects (every csproj under src/backend).</summary>
    public static IEnumerable<string> BackendProjects() =>
        Directory.EnumerateFiles(Backend, "*.csproj", SearchOption.AllDirectories);

    /// <summary>True for build output, dependency folders and agent worktrees that are not part of the repository sources.</summary>
    public static bool IsExcluded(string path)
    {
        var sep = Path.DirectorySeparatorChar;
        // Judge the path inside the repository, so a checkout under an excluded folder name (an agent worktree) is not excluded as a whole.
        path = Path.GetRelativePath(Root, path);
        path = sep + path;
        return new[] { "obj", "bin", "node_modules", ".claude", ".git" }
            .Any(segment => path.Contains($"{sep}{segment}{sep}", StringComparison.Ordinal));
    }

    /// <summary>Source files in the repository that the architecture rules govern, minus excluded folders.</summary>
    public static IEnumerable<string> RepositorySourceFiles() =>
        Directory.EnumerateFiles(Root, "*.cs", SearchOption.AllDirectories).Where(f => !IsExcluded(f));
}
