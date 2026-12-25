using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// Rule-based reach estimate (ADR-0022 decision 9, BR-SKILL-ACTIVATION). Small only when the change is text-only, touches one
/// agent, names no tool and no line it adds or removes touches a never-small topic. The topic list and the rules are code: they
/// change only through a pull request.
/// </summary>
internal static partial class ReachEstimator
{
    private static readonly (string Topic, Regex Pattern)[] Topics =
    [
        ("read", Word(@"read(s|ing)?")),
        ("grant", Word(@"grant\w*")),
        ("limit", Word(@"limit\w*")),
        ("confirm", Word(@"confirm\w*")),
        ("notice", Word(@"notice[sd]?")),
        ("hosted model", Word(@"hosted\s+models?")),
        ("home", Word(@"homes?")),
        ("documents", Word(@"documents?")),
        ("children", Word(@"children|child")),
        ("cases", Word(@"cases?")),
        ("verifier", Word(@"verifier\w*")),
        ("policy", Word(@"polic(y|ies)")),
    ];

    private static readonly HashSet<string> KnownTools = [ToolNames.SearchKnowledge, ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult];

    [GeneratedRegex("`(?<name>[a-z][a-z0-9]*(?:_[a-z0-9]+)+)`", RegexOptions.CultureInvariant)]
    private static partial Regex BacktickedToolName();

    private static Regex Word(string body) => new($@"\b(?:{body})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    public static IReadOnlyList<string> NeverSmallTopics { get; } = [.. Topics.Select(t => t.Topic)];

    public static ReachEstimate Estimate(ReachInput input)
    {
        var reasons = new List<string>();
        if (input.ActiveFormat != SkillFormats.Markdown || input.ProposedFormat != SkillFormats.Markdown) reasons.Add(ReachReasons.NotTextOnly);
        if (input.AffectedAgents.Count == 0) reasons.Add(ReachReasons.NoAgent);
        else if (input.AffectedAgents.Count > 1) reasons.Add(ReachReasons.SeveralAgents);

        var changed = ChangedLines(input.ActiveContent, input.ProposedContent);
        if (changed.Any(NamesATool)) reasons.Add(ReachReasons.ToolChange);
        foreach (var (topic, pattern) in Topics)
            if (changed.Any(line => pattern.IsMatch(line))) reasons.Add(ReachReasons.TopicPrefix + topic);

        return new ReachEstimate(reasons.Count == 0 ? ReachLevel.Small : ReachLevel.Wide, reasons);
    }

    private static bool NamesATool(string line) =>
        BacktickedToolName().IsMatch(line) || KnownTools.Any(t => line.Contains(t, StringComparison.Ordinal));

    /// <summary>The lines added or removed: those whose text is in one version more often than in the other.</summary>
    private static List<string> ChangedLines(string active, string proposed)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in Lines(active)) counts[line] = counts.GetValueOrDefault(line) + 1;
        foreach (var line in Lines(proposed)) counts[line] = counts.GetValueOrDefault(line) - 1;
        return [.. counts.Where(c => c.Value != 0).Select(c => c.Key)];
    }

    private static IEnumerable<string> Lines(string text) =>
        text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
}
