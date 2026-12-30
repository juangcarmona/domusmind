using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Executor;

/// <summary>Initialize only the empty bounded volume, then run the qualified CLI outside the source directory.</summary>
[SupportedOSPlatform("linux")]
internal static class RepositoryWorker
{
    internal static async Task<LocalEngineResult> RunAsync(CancellationToken ct)
    {
        if (UnixPeerIdentity.CurrentUserId != 10000) return new(false, null, "worker_identity_refused");
        try
        {
            var bytes = RepositoryInstallation.ReadBounded("/input/preparation.json", 4 * 1024 * 1024);
            var input = JsonSerializer.Deserialize(bytes, RepositoryPreparationJson.Default.RepositoryWorkerInput);
            if (input?.Question is not { Length: > 0 and <= NodeExecutionProtocol.MaximumInstructionCharacters } || input.ExecutionId == Guid.Empty)
                return new(false, null, "preparation_input_refused");
            RepositorySnapshot.Validate(input.Source);
            if (Directory.EnumerateFileSystemEntries("/workspace").Any()) return new(false, null, "workspace_not_empty");
            foreach (var file in input.Source.Files)
            {
                var path = Path.Combine("/workspace", file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await using var target = new FileStream(path, new FileStreamOptions
                {
                    Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None,
                    UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
                });
                var content = System.Text.Encoding.UTF8.GetBytes(file.Content);
                await target.WriteAsync(content, ct);
            }
            await File.WriteAllTextAsync(Path.Combine("/workspace", RepositoryPreparationProtocol.WorkspaceMarker),
                input.ExecutionId.ToString("N") + "|" + RepositorySnapshot.Digest(input.Source), ct);
            var question = new RepositoryEngineQuestion(input.Question, input.Source.AllowedPaths,
                input.Source.RepositoryFullName, input.Source.BaseRevision);
            return await OpenCodeRelay.RunAsync(ct, question);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return new(false, null, "preparation_workspace_refused");
        }
    }
}
