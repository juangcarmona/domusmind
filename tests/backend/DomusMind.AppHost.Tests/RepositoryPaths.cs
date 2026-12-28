namespace DomusMind.AppHost.Tests;

internal static class RepositoryPaths
{
    public static string Root { get; } = FindRoot();

    public static string DevPostgres => Path.Combine(Root, "infra", "dev-postgres");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DomusMind.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("DomusMind.slnx was not found above the test output.");
    }
}
