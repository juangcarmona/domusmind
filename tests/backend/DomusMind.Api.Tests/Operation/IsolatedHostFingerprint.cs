using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Mechanical host/source evidence only; no generated interpretation is accepted as a claim about side effects.</summary>
[SupportedOSPlatform("linux")]
internal static class IsolatedHostFingerprint
{
    internal static async Task<Dictionary<string, string>> ReadAsync(CancellationToken ct)
    {
        var result = new Dictionary<string, string>();
        foreach (var path in new[] { "/etc/hostname", "/etc/hosts", "/etc/machine-id" })
        {
            var bytes = await File.ReadAllBytesAsync(path, ct);
            result[path] = Convert.ToHexStringLower(SHA256.HashData(bytes)) + "|" + File.GetUnixFileMode(path)
                + "|" + File.GetLastWriteTimeUtc(path).Ticks;
        }
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "DomusMind.slnx")))
            root = root.Parent ?? throw new IOException("Qualification source checkout is unavailable.");
        result["repository-head"] = await GitAsync(root.FullName, ["rev-parse", "HEAD"], ct);
        var source = await GitAsync(root.FullName, ["diff", "--binary", "HEAD", "--"], ct);
        result["repository-tracked-diff"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
        return result;
    }

    private static async Task<string> GitAsync(string root, string[] arguments, CancellationToken ct)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = root, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["GIT_OPTIONAL_LOCKS"] = "0";
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var git = Process.Start(start) ?? throw new IOException("Source fingerprint could not start.");
        var output = git.StandardOutput.ReadToEndAsync(ct); var error = git.StandardError.ReadToEndAsync(ct);
        await git.WaitForExitAsync(ct); await error;
        if (git.ExitCode != 0) throw new IOException("Source fingerprint is unavailable.");
        return await output;
    }
}
