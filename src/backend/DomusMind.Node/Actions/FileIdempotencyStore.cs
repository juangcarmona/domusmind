using DomusMind.Node.Protocol;

namespace DomusMind.Node.Actions;

/// <summary>One small file per key in the state directory. The file exists before the action runs.</summary>
public sealed class FileIdempotencyStore(string directory) : IIdempotencyStore
{
    public StoredAction? Get(string key) => throw new NotImplementedException();

    public void Begin(string key) => throw new NotImplementedException();

    public void Complete(string key, NodeResult result) => throw new NotImplementedException();
}
