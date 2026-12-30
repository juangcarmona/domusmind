using System.Diagnostics;
using System.Runtime.Versioning;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Disposable synthetic Git checkout. Git is used by fixture setup/inspection, never by the application helper.</summary>
[SupportedOSPlatform("linux")]
internal sealed class ApplicationGitFixture : IAsyncDisposable
{
    internal string Root { get; } = Path.Combine("/tmp", "dm662-git-" + Guid.NewGuid().ToString("N"));
    internal const string SourcePath = "src/example.mjs";
    internal string FilePath => Path.Combine(Root, SourcePath);
    internal string BaseRevision { get; private set; } = "";
    internal Guid TargetId { get; } = Guid.NewGuid();
    internal Guid Revision { get; } = Guid.NewGuid();
    internal static async Task<ApplicationGitFixture> CreateAsync(CancellationToken ct)
    {
        var fixture = new ApplicationGitFixture();
        try
        {
            ExecutionDirectory.EnsurePrivate(fixture.Root); ExecutionDirectory.EnsurePrivate(Path.Combine(fixture.Root, "src"));
            await File.WriteAllTextAsync(fixture.FilePath, "export const value = 1;\n", ct);
            File.SetUnixFileMode(fixture.FilePath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            await fixture.GitAsync(["init", "--initial-branch=qualification"], ct);
            await fixture.GitAsync(["add", "--", SourcePath], ct);
            await fixture.GitAsync(["-c", "user.name=DomusMind qualification", "-c", "user.email=qualification@example.test", "commit", "-m", "Synthetic application source"], ct);
            fixture.BaseRevision = (await fixture.GitAsync(["rev-parse", "HEAD"], ct)).Trim();
            await fixture.GitAsync(["checkout", "--detach", fixture.BaseRevision], ct);
            File.SetUnixFileMode(Path.Combine(fixture.Root, ".git"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            File.SetUnixFileMode(Path.Combine(fixture.Root, ".git", "HEAD"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            await File.AppendAllTextAsync(Path.Combine(fixture.Root, ".git", "info", "exclude"), "\nsrc/" + RepositoryApplicationProtocol.StagingDirectoryName + "/\n", ct);
            ExecutionDirectory.EnsurePrivate(Path.Combine(fixture.Root, "src", RepositoryApplicationProtocol.StagingDirectoryName));
            return fixture;
        }
        catch { await fixture.DisposeAsync(); throw; }
    }
    internal async Task<string> GitAsync(string[] arguments, CancellationToken ct)
    {
        var start = new ProcessStartInfo("/usr/bin/git") { WorkingDirectory = Root, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment.Clear(); start.Environment["PATH"] = "/usr/bin:/bin"; start.Environment["HOME"] = Root;
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1"; start.Environment["GIT_CONFIG_GLOBAL"] = "/dev/null"; start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.ArgumentList.Add("-c"); start.ArgumentList.Add("core.hooksPath=/dev/null");
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new IOException("Fixture Git did not start.");
        var output = process.StandardOutput.ReadToEndAsync(ct); var error = process.StandardError.ReadToEndAsync(ct);
        try { await process.WaitForExitAsync(ct).WaitAsync(TimeSpan.FromSeconds(10), ct); }
        catch { if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); } throw; }
        await error; if (process.ExitCode != 0) throw new IOException("Fixture Git failed."); return await output;
    }
    public ValueTask DisposeAsync() { if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true); return ValueTask.CompletedTask; }
}
