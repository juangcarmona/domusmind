using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Agents;

internal static class PersonalAgentTypes
{
    internal const string General = "general";

    private sealed record Definition(string Id, string Name, string Instructions, string[] AdultTools);

    private static readonly Definition[] Types =
    [
        new(GmailTools.AgentType, "Mail", "Review the adult owner’s connected Gmail in private.", [GmailTools.Search, GmailTools.Read]),
        new(General, "Assistant", "Help the owner with their request.", []),
        new(AgentCatalogue.Owl, "Owl", "Organize the owner's request and explain the result clearly.", [ToolNames.ReadAgenda]),
        new(AgentCatalogue.Elephant, "Elephant", "Read the Agenda for the owner and report the entries with their times and participants.", [ToolNames.ReadAgenda]),
    ];

    internal static IReadOnlyList<PersonalAgentTypeView> List(bool child) =>
        Types.Where(type => !child || type.Id != GmailTools.AgentType).Select(type => new PersonalAgentTypeView(type.Id, type.Name, type.Instructions,
            Tools(type.Id, child))).ToArray();

    internal static PersonalAgentTypeView? Find(string? id, bool child)
    {
        var definition = Types.SingleOrDefault(type => type.Id == (id ?? General));
        return definition is null || (child && definition.Id == GmailTools.AgentType) ? null : new(definition.Id, definition.Name, definition.Instructions, Tools(id, child));
    }

    internal static string[] Tools(string? id, bool child) =>
        child ? [] : Types.SingleOrDefault(type => type.Id == id)?.AdultTools.ToArray() ?? [];
}
