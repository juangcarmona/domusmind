using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Administrator-selected local paths. They never enter a node offer or model context.</summary>
internal sealed record RepositoryLauncherConfiguration(int Version, bool Enabled, Guid WorkspaceId, Guid Revision,
    string SourceFile, string TestRecipeFile)
{
    internal bool Valid() => Version == 1 && (!Enabled || WorkspaceId != Guid.Empty && Revision != Guid.Empty)
        && LauncherConfiguration.SafePath(SourceFile) && LauncherConfiguration.SafePath(TestRecipeFile);
}

/// <summary>One curated export, recipe and trusted runtime identity, independently checked by the privileged launcher.</summary>
[SupportedOSPlatform("linux")]
internal sealed record RepositoryInstallation(RepositorySourceSnapshot Source, string SourceSha256, string RuntimeSha256,
    byte[] Recipe)
{
    internal static RepositoryInstallation? Load(LauncherConfiguration config)
    {
        if (!config.Enabled || config.Repository is not { Enabled: true } repository || !repository.Valid()) return null;
        try
        {
            var owner = UnixPeerIdentity.CurrentUserId;
            if (!UnixFileOwnership.IsAdministratorFile(repository.SourceFile, owner, executable: false)
                || !UnixFileOwnership.IsAdministratorFile(repository.TestRecipeFile, owner, executable: false)) return null;
            var sourceBytes = ReadBounded(repository.SourceFile, 4 * 1024 * 1024);
            var source = JsonSerializer.Deserialize(sourceBytes, RepositoryPreparationJson.Default.RepositorySourceSnapshot);
            if (source is null || source.WorkspaceId != repository.WorkspaceId) return null;
            var sourceHash = RepositorySnapshot.Digest(source);
            var recipe = ReadBounded(repository.TestRecipeFile, 65536);
            if (recipe.Length == 0 || Convert.ToHexStringLower(SHA256.HashData(recipe)) != source.TestRecipeSha256) return null;
            var definition = $"repository-runtime-v1|{repository.Revision:N}|{sourceHash}|{source.TestRecipeSha256}"
                + $"|{config.WorkerSha256.ToLowerInvariant()}|{NodeExecutionProtocol.EngineSha256}|{RepositoryPreparationProtocol.RuntimeImage}"
                + $"|{RepositoryPreparationProtocol.TestCommand}|{RepositoryPreparationProtocol.WorkspaceBytes}"
                + $"|{RepositoryPreparationProtocol.WorkspaceInodes}|{RepositoryPreparationProtocol.MaximumArtifactBytes}";
            return new(source, sourceHash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(definition))), recipe);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    internal bool Matches(RepositoryLauncherBinding? binding) => binding is not null && binding.WorkspaceId == Source.WorkspaceId
        && binding.SourceSha256 == SourceSha256 && binding.RuntimeSha256 == RuntimeSha256;

    internal static byte[] ReadBounded(string path, int maximum)
    {
        using var file = File.OpenRead(path);
        if (file.Length < 0 || file.Length > maximum) throw new InvalidDataException("Installed source exceeds its bound.");
        var bytes = new byte[checked((int)file.Length)];
        file.ReadExactly(bytes);
        if (file.ReadByte() != -1) throw new InvalidDataException("Installed source changed while reading.");
        return bytes;
    }
}
