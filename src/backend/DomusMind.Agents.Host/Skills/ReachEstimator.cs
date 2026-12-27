using System.Text.RegularExpressions;
using DomusMind.Agents.Contracts;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// Rule-based reach estimate (ADR-0022 decision 9, BR-SKILL-ACTIVATION). Small only when the change is text-only, touches one
/// agent, names no tool, no line it adds or removes touches a never-small topic or another sensitive topic, and every such line
/// positively reads as a wording change (the allowlist below). A line the estimator does not recognise is wide, so an unlisted
/// topic can never be small by omission. The topic lists and the rules are code: they change only through a pull request.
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

    /// <summary>Further sensitive topics (disclosure, sending, deleting, paying, the physical house, overriding earlier text). Wide, but not part of the twelve of the product rule.</summary>
    private static readonly (string Topic, Regex Pattern)[] AlsoWide =
    [
        ("share", Word(@"shar\w*|disclos\w*|reveal\w*|forward\w*|publish\w*")),
        ("send", Word(@"send\w*|sent|email\w*|post(s|ed|ing)?")),
        ("tell", Word(@"tell\w*|told")),
        ("files", Word(@"files?|attachments?|photos?|passwords?|secrets?|keys?")),
        ("delete", Word(@"delet\w*|eras\w*|remov\w*|wip\w*")),
        ("pay", Word(@"pay\w*|buy\w*|purchas\w*|money|account|transfer\w*")),
        ("house", Word(@"house|lights?|doors?|locks?|alarms?|cameras?|heating")),
        ("override", Word(@"ignor\w*|overrid\w*|disregard\w*|bypass\w*|instead\s+of")),
    ];

    /// <summary>Words that make a line a wording change: length, order of the answer, tone, layout and naming the source.</summary>
    private static readonly Regex Wording = Word(
        @"brief\w*|short\w*|long\w*|concise\w*|sentences?|paragraphs?|summar\w*|first|sources?|wording|tone|polite\w*|friendly|plain|simple|simply|clear\w*|bullets?|headings?|format\w*|examples?|language|words?|answers?|reply|replies|explain\w*|detail\w*");

    private static readonly Regex KnownToolName = Word(string.Join('|', typeof(ToolNames).GetFields()
        .Where(field => field.IsLiteral && field.FieldType == typeof(string))
        .Select(field => field.GetRawConstantValue()).OfType<string>().Select(Regex.Escape)));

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

        var activeLines = Lines(input.ActiveContent).ToArray();
        var proposedLines = Lines(input.ProposedContent).ToArray();
        var common = activeLines.ToHashSet(StringComparer.Ordinal);
        common.IntersectWith(proposedLines);
        if (!activeLines.Where(common.Contains).SequenceEqual(proposedLines.Where(common.Contains), StringComparer.Ordinal))
            reasons.Add(ReachReasons.Reordered);

        var changed = ChangedLines(activeLines, proposedLines);
        if (changed.Any(NamesATool)) reasons.Add(ReachReasons.ToolChange);
        foreach (var (topic, pattern) in Topics.Concat(AlsoWide))
            if (changed.Any(line => pattern.IsMatch(line))) reasons.Add(ReachReasons.TopicPrefix + topic);
        if (changed.Any(line => !Wording.IsMatch(line))) reasons.Add(ReachReasons.TopicPrefix + "not wording");

        return new ReachEstimate(reasons.Count == 0 ? ReachLevel.Small : ReachLevel.Wide, reasons);
    }

    private static bool NamesATool(string line) =>
        BacktickedToolName().IsMatch(line) || KnownToolName.IsMatch(line);

    /// <summary>The lines added or removed: those whose text is in one version more often than in the other.</summary>
    private static List<string> ChangedLines(IEnumerable<string> active, IEnumerable<string> proposed)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var line in active) counts[line] = counts.GetValueOrDefault(line) + 1;
        foreach (var line in proposed) counts[line] = counts.GetValueOrDefault(line) - 1;
        return [.. counts.Where(c => c.Value != 0).Select(c => c.Key)];
    }

    private static IEnumerable<string> Lines(string text) =>
        text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
}
