using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Actions;

/// <summary>One small file per key in the state directory. The file exists before the action runs; a key never names a path.</summary>
public sealed class FileIdempotencyStore(string directory) : IIdempotencyStore
{
    public StoredAction? Get(string key)
    {
        var path = PathFor(key);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var bytes = File.ReadAllBytes(path);
            var result = bytes.Length == 0 ? null : JsonSerializer.Deserialize(bytes, NodeProtocolJson.Default.NodeResult);
            return new StoredAction(result);
        }
        catch (JsonException)
        {
            return new StoredAction(null);
        }
    }

    public void Begin(string key)
    {
        Directory.CreateDirectory(directory);
        using var stream = new FileStream(PathFor(key), FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read);
        stream.Flush(flushToDisk: true);
    }

    public void Complete(string key, NodeResult result)
    {
        Directory.CreateDirectory(directory);
        var path = PathFor(key);
        var temp = path + ".tmp";
        using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, result, NodeProtocolJson.Default.NodeResult);
            stream.Flush(flushToDisk: true);
        }

        File.Move(temp, path, overwrite: true);
    }

    private string PathFor(string key) =>
        Path.Combine(directory, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key))) + ".json");
}
