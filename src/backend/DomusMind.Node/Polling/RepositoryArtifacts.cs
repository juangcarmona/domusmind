using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Identity;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Polling;

/// <summary>One bounded artifact transfer from the authenticated launcher, retained privately before core delivery.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryArtifacts
{
    internal static async Task<(RepositoryPreparationArtifact Artifact, string Hash)?> ReadAsync(NodeConfig config, Guid id, long generation, CancellationToken ct)
    {
        var root = Path.Combine(config.StateDirectory, "repository-artifacts"); ExecutionDirectory.EnsurePrivate(root);
        var path = Path.Combine(root, id.ToString("N") + ".json");
        byte[] bytes;
        if (File.Exists(path))
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || new FileInfo(path).Length > RepositoryPreparationProtocol.MaximumArtifactBytes)
                throw new IOException("Retained artifact differs.");
            bytes = await File.ReadAllBytesAsync(path, ct);
        }
        else
        {
            await using var launcher = await NodeLauncherConnection.ConnectAsync(config.Execution!, ct, RepositoryPreparationProtocol.Profile);
            await launcher.SendAsync(new(1, "artifact", id, generation, RepositoryPreparationProtocol.Profile), ct);
            var message = await launcher.ReadAsync(ct);
            if (message.ExecutionId != id || message.Generation != generation) throw new IOException("Artifact identity differs.");
            if (message.Kind == "artifact-unavailable") return null;
            if (message.Kind != "artifact" || message.Body is not { Length: > 0 and <= 2048 }) throw new IOException("Artifact header differs.");
            var header = JsonSerializer.Deserialize(message.Body, RepositoryPreparationJson.Default.RepositoryArtifactHeader);
            if (header is null || header.Length is <= 0 or > RepositoryPreparationProtocol.MaximumArtifactBytes
                || !RepositoryWorkspaceRules.Hex(header.Sha256, 64)) throw new IOException("Artifact size or identity is invalid.");
            using var buffer = new MemoryStream(header.Length);
            while (buffer.Length < header.Length)
            {
                var chunk = await launcher.ReadArtifactChunkAsync(ct) ?? throw new IOException("Artifact transfer is incomplete.");
                if (chunk.Length is <= 0 or > RepositoryPreparationProtocol.ArtifactChunkBytes || buffer.Length + chunk.Length > header.Length)
                    throw new IOException("Artifact chunk exceeds its bound.");
                buffer.Write(chunk);
            }
            bytes = buffer.ToArray();
            if (Convert.ToHexStringLower(SHA256.HashData(bytes)) != header.Sha256) throw new IOException("Artifact digest differs.");
            var incoming = JsonSerializer.Deserialize(bytes, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
            if (!RepositoryArtifactRules.Valid(incoming) || incoming!.ExecutionId != id)
                throw new IOException("Incoming artifact is invalid.");
            var pending = path + ".pending-" + Guid.NewGuid().ToString("N");
            await using (var file = new FileStream(pending, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write,
                Share = FileShare.None, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
            { await file.WriteAsync(bytes, ct); file.Flush(flushToDisk: true); }
            File.Move(pending, path, overwrite: false); ExecutionDirectory.Flush(root);
        }
        var artifact = JsonSerializer.Deserialize(bytes, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
        if (!RepositoryArtifactRules.Valid(artifact) || artifact!.ExecutionId != id) throw new IOException("Retained artifact is invalid.");
        return (artifact, Convert.ToHexStringLower(SHA256.HashData(bytes)));
    }

    internal static async Task RecoverAsync(NodeConfig config, ExecutionCoreClient core, Guid id, long generation, CancellationToken ct)
    {
        var result = await ReadAsync(config, id, generation, ct);
        if (result is { } captured)
        {
            var accepted = await core.RepositoryArtifactAsync(id, new(generation, captured.Hash, captured.Artifact), ct);
            if (accepted.ReceiptAttached) await AcknowledgeAsync(config, id, generation, captured.Hash, ct);
        }
    }

    internal static async Task AcknowledgeAsync(NodeConfig config, Guid id, long generation, string hash, CancellationToken ct)
    {
        await using var launcher = await NodeLauncherConnection.ConnectAsync(config.Execution!, ct, RepositoryPreparationProtocol.Profile);
        await launcher.SendAsync(new(1, "acknowledge-capture", id, generation, RepositoryPreparationProtocol.Profile, Body: hash), ct);
        var receipt = await launcher.ReadAsync(ct);
        if (receipt.Kind != "capture-acknowledged" || receipt.ExecutionId != id || receipt.Generation != generation
            || receipt.Body != hash || receipt.ProcessStopped != true) throw new IOException("Capture cleanup is unconfirmed.");
    }
}
