using DomusMind.Node.Protocol;

namespace DomusMind.Node.Actions;

/// <summary>What is stored for a key. A null result means the action began but its result was never recorded.</summary>
public sealed record StoredAction(NodeResult? Result);

/// <summary>Records each action key before the action runs, so a repeated key never runs twice (BR-MACHINE-CHANGES).</summary>
public interface IIdempotencyStore
{
    StoredAction? Get(string key);

    void Begin(string key);

    void Complete(string key, NodeResult result);
}
