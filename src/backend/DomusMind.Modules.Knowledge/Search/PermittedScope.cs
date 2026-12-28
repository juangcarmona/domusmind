using DomusMind.Modules.Knowledge.Contracts;

namespace DomusMind.Modules.Knowledge.Search;

/// <summary>
/// The sources and exact versions one caller may read, fixed before any matching (ADR-0021 decision 4). The type and its constructor are
/// internal and only <see cref="ScopeResolver"/> calls it; an architecture test and a compile-fail fixture hold that rule.
/// </summary>
internal sealed class PermittedScope
{
    internal PermittedScope(IReadOnlyList<PermittedVersion> versions) => Versions = versions;

    public IReadOnlyList<PermittedVersion> Versions { get; }

    public bool IsEmpty => Versions.Count == 0;
}
