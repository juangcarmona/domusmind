using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>
/// Decides, once, before the first model call of a request, whether a hosted endpoint may ever answer it (ADR-0028 decisions
/// 3 and 4). A request is local only when its agent, or an agent it delegates to, holds a tool that reads household documents,
/// or when document content is already marked. An unknown agent is local only. The decision is stored on the root; parts
/// inherit it and can only tighten it.
/// </summary>
internal static class ModelRouting
{
    private static readonly string[] DocumentTools = [ToolNames.SearchKnowledge];

    /// <summary>
    /// Decides for the agent that starts a request. The member's text is never itself a document mark: marks come from
    /// passages the core returned, not from what a member typed.
    /// </summary>
    public static string Decide(string agent, string input, bool documentMarked = false)
    {
        ArgumentNullException.ThrowIfNull(input);
        return AgentCatalogue.Find(agent) is { } entry
            ? Decide(HasDocumentTools(entry), documentMarked)
            : WorkRoutings.LocalOnly;
    }

    public static string Decide(bool agentHasDocumentTools, bool documentMarked) =>
        agentHasDocumentTools || documentMarked ? WorkRoutings.LocalOnly : WorkRoutings.HostedAllowed;

    private static bool HasDocumentTools(AgentCatalogue.Entry entry) =>
        entry.Tools.Any(DocumentTools.Contains)
        || entry.Delegates.Any(name => AgentCatalogue.Find(name) is { } delegateEntry && HasDocumentTools(delegateEntry));
}
