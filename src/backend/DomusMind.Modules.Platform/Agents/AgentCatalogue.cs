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
    internal const string Owl = "owl";
    internal const string Elephant = "elephant";
    internal const string Squirrel = "squirrel";
    internal const string Gecko = "gecko";
    internal static IReadOnlyList<string> PrivateHomeReferenceTools { get; } =
        [ToolNames.RecallHomeReference, ToolNames.RememberHomeReference];

    internal sealed record Entry(string Name, string[] Tools, string[] Delegates);

    private static readonly Entry[] Entries =
    [
        new(Owl, [TelegramToolNames.OfferPlan, ToolNames.AddShopping, ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult, ToolNames.ReadHome, ToolNames.OfferHomeAction, ToolNames.ReadAgenda], ["beaver", Elephant, Squirrel, Gecko]),
        new("beaver", [ToolNames.SearchKnowledge], []),
        new(Elephant, [ToolNames.ReadAgenda], []),
        new(Squirrel, [ToolNames.ReadShopping, ToolNames.AddShopping], []),
        new(Gecko, [ToolNames.ListHomeEntities, ToolNames.ReadHome, ToolNames.OfferHomeAction], []),
    ];

    internal static IReadOnlyList<string> Capabilities(Entry entry) => entry.Name == Gecko
        ? [.. entry.Tools, ToolNames.InspectHomeSetup, ToolNames.ProposeHomeClassification, ToolNames.RecallRememberedFacts, .. PrivateHomeReferenceTools]
        : [.. entry.Tools, ToolNames.RecallRememberedFacts];

    public static IReadOnlyList<FamilyAgentModel> GetFamilyAgents() =>
        [.. Entries.Select(e => new FamilyAgentModel(e.Name, Capabilities(e), e.Delegates))];

    public static IReadOnlyList<string> Names => [.. Entries.Select(e => e.Name)];

    public static Entry? Find(string name) => Entries.FirstOrDefault(e => string.Equals(e.Name, name, StringComparison.Ordinal));

    internal static bool RequiresAdultChat(string? name) => name is Elephant or Squirrel;

    internal static bool MayDelegate(Entry source, string target, RequestGrant grant) =>
        source.Delegates.Contains(target, StringComparer.Ordinal) &&
        Find(target) is { } specialist && specialist.Tools.All(grant.Tools.Contains);

    public static IReadOnlySet<string> ToolsForRequest(bool adultChat, bool childChat) => Entries
        .Where(entry => adultChat || !RequiresAdultChat(entry.Name))
        .SelectMany(entry => entry.Tools)
        .Where(tool => adultChat || tool != ToolNames.ReadAgenda)
        .Where(tool => adultChat || childChat || tool is not (ToolNames.AddShopping or TelegramToolNames.OfferPlan))
        .ToHashSet(StringComparer.Ordinal);
}
