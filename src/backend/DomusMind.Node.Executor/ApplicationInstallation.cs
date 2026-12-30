using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

internal sealed record ApplicationLauncherConfiguration(int Version, bool Enabled, Guid TargetId, Guid Revision, string Label,
    string RepositoryDirectory, string SourcePath, string RepositoryFullName, long RepositoryId, string BaseRevision)
{
    internal bool Valid() => Version == 1 && LauncherConfiguration.SafePath(RepositoryDirectory)
        && RepositoryWorkspaceRules.SafeRelativePath(SourcePath) && SourcePath.Contains('/')
        && RepositoryWorkspaceRules.RepositoryName(RepositoryFullName) && RepositoryId > 0 && RepositoryWorkspaceRules.Hex(BaseRevision, 40)
        && Label is { Length: > 0 and <= 100 } && !Label.Any(char.IsControl)
        && (!Enabled || TargetId != Guid.Empty && Revision != Guid.Empty);
}

/// <summary>Resolve the one local target. Readiness is an observation, never authority or a writable path from the wire.</summary>
[SupportedOSPlatform("linux")]
internal sealed record ApplicationInstallation(ApplicationLauncherConfiguration Configuration, string FilePath, string StagingDirectory,
    ApplicationFileIdentity Identity, RepositoryApplicationTarget Target)
{
    internal static ApplicationInstallation? Load(LauncherConfiguration config)
    {
        if (!config.Enabled || config.Application is not { Enabled: true } target || !target.Valid()) return null;
        try
        {
            var administrator = UnixPeerIdentity.CurrentUserId;
            if (!UnixFileOwnership.IsAdministratorDirectory(target.RepositoryDirectory, administrator, privateAccess: false)) return null;
            var path = Path.Combine(target.RepositoryDirectory, target.SourcePath);
            var staging = Path.Combine(Path.GetDirectoryName(path)!, RepositoryApplicationProtocol.StagingDirectoryName);
            var identity = ApplicationFileBoundary.PlainFile(path, administrator);
            if (identity is null || !ApplicationFileBoundary.PrivateStaging(Path.GetDirectoryName(path)!, staging, administrator)
                || ReadHead(target) != target.BaseRevision) return null;
            var bytes = RepositoryInstallation.ReadBounded(path, RepositoryApplicationProtocol.MaximumFileBytes);
            RepositorySnapshot.ContentBytes(new UTF8Encoding(false, true).GetString(bytes));
            var runtime = $"application-runtime-v1|{target.TargetId:N}|{target.Revision:N}|{target.RepositoryDirectory}|{target.SourcePath}"
                + $"|{target.RepositoryFullName}|{target.RepositoryId}|{target.BaseRevision}|{config.WorkerSha256}|{RepositoryApplicationProtocol.Operation}"
                + $"|{RepositoryApplicationProtocol.MaximumFileBytes}|{RepositoryApplicationProtocol.MaximumRuntimeSeconds}|{RepositoryApplicationProtocol.MaximumRetained}";
            return new(target, path, staging, identity, new(1, target.TargetId, target.Revision, target.Label, target.RepositoryFullName,
                target.RepositoryId, target.BaseRevision, target.SourcePath, Convert.ToHexStringLower(SHA256.HashData(bytes)),
                Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(runtime)))));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        { return null; }
    }

    internal static string? ReadHead(ApplicationLauncherConfiguration target)
    {
        var git = Path.Combine(target.RepositoryDirectory, ".git");
        var head = Path.Combine(git, "HEAD");
        if (!UnixFileOwnership.IsAdministratorDirectory(git, UnixPeerIdentity.CurrentUserId, privateAccess: false)
            || !UnixFileOwnership.IsAdministratorFile(head, UnixPeerIdentity.CurrentUserId, executable: false)) return null;
        var bytes = RepositoryInstallation.ReadBounded(head, 41);
        if (bytes.Length is not (40 or 41) || bytes.Length == 41 && bytes[40] != (byte)'\n') return null;
        var value = Encoding.ASCII.GetString(bytes.AsSpan(0, 40));
        return RepositoryWorkspaceRules.Hex(value, 40) ? value : null;
    }
}
