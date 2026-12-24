using System.Security.Cryptography;
using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Policy;

/// <summary>The outcome of reading the policy file. <see cref="Policy"/> is null when the file cannot be trusted.</summary>
public sealed record PolicyState(NodePolicy? Policy, PolicyInfo Info)
{
    public const string Unavailable = "unavailable";
}

/// <summary>Loads the policy read-only. Any failure gives no policy, so every request is refused (fail closed).</summary>
public static class PolicyLoader
{
    public static PolicyState Load(string path) => throw new NotImplementedException();

    /// <summary>A policy that lists something outside the closed catalogue, or arguments the entry does not take, is invalid.</summary>
    private static bool IsValid(NodePolicy policy) =>
        !string.IsNullOrWhiteSpace(policy.Version)
        && policy.Readings is not null && policy.Actions is not null
        && policy.Readings.All(e => e is not null && NodeCatalogue.IsReading(e.Id) && ArgumentsFit(e))
        && policy.Actions.All(e => e is not null && NodeCatalogue.IsAction(e.Id) && ArgumentsFit(e));

    private static bool ArgumentsFit(PolicyEntry entry)
    {
        var allowed = NodeCatalogue.ArgumentNames(entry.Id);
        var given = entry.Arguments ?? [];
        return given.Count == allowed.Count && allowed.All(given.ContainsKey);
    }
}
