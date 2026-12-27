using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// The agents the core knows (ADR-0028), defined in code so a name in a stored item is never taken on trust. They are
/// family agents: they work only for a household member and never for a guest. The tools of an agent are names; the
/// host builds the typed functions and the core enforces the allowlist on every call.
/// </summary>
internal static class AgentCatalogue
{
    internal const string Elephant = "elephant";
    internal const string Squirrel = "squirrel";

    internal sealed record Entry(string Name, string[] Tools, string[] Delegates);

    private static readonly Entry[] Entries =
    [
        new("owl", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult, ToolNames.ReadHome, ToolNames.OfferHomeAction], ["beaver"]),
        new("beaver", [ToolNames.SearchKnowledge], []),
        new(Elephant, [ToolNames.ReadAgenda], []),
        new(Squirrel, [ToolNames.ReadShopping], []),
    ];

    public static IReadOnlyList<FamilyAgentModel> GetFamilyAgents() =>
        [.. Entries.Select(e => new FamilyAgentModel(e.Name, e.Tools, e.Delegates))];

    public static IReadOnlyList<string> Names => [.. Entries.Select(e => e.Name)];

    public static Entry? Find(string name) => Entries.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.Ordinal));

    internal static bool RequiresAdultChat(string? name) => name is Elephant or Squirrel;

    public static IReadOnlySet<string> AllTools() => Entries.SelectMany(e => e.Tools).ToHashSet(StringComparer.Ordinal);
}
