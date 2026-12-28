using FluentAssertions;

namespace DomusMind.Api.Tests.Guardrails;

/// <summary>
/// The one list of violations that exist today (architecture/known-violations.txt). A guardrail compares what it finds with its entries:
/// a violation that is not listed fails, and so does an entry that no longer applies. scripts/check-guardrail-lists-only-shrink.sh
/// refuses added lines in a pull request.
/// </summary>
internal static class KnownViolations
{
    internal sealed record Entry(string Rule, string Subject, string Issue, string Reason);

    public static string FilePath => Path.Combine(RepositoryRoot.Path, "architecture", "known-violations.txt");

    public static IReadOnlyList<Entry> Read() => Parse(File.ReadAllLines(FilePath));

    internal static IReadOnlyList<Entry> Parse(IEnumerable<string> lines) =>
        [.. lines.Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')).Select(ParseLine)];

    private static Entry ParseLine(string line)
    {
        var parts = line.Split('|', StringSplitOptions.TrimEntries);
        if (parts.Length != 4 || parts.Any(string.IsNullOrEmpty) || !parts[2].StartsWith('#') || !int.TryParse(parts[2][1..], out _))
            throw new FormatException($"Expected 'rule | subject | #issue | reason' but found: {line}");
        return new Entry(parts[0], parts[1], parts[2], parts[3]);
    }

    public static void Verify(string rule, IEnumerable<string> found)
    {
        var actual = found.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        Record(rule, actual);
        var (added, resolved) = Compare(rule, actual, Read());

        added.Should().BeEmpty($"{rule}: these violations are new. Fix them; the list of known violations does not grow");
        resolved.Should().BeEmpty($"{rule}: these entries no longer apply. Remove them from architecture/known-violations.txt");
    }

    internal static (string[] Added, string[] Resolved) Compare(string rule, IReadOnlyCollection<string> actual, IReadOnlyCollection<Entry> known)
    {
        var listed = known.Where(entry => entry.Rule == rule).Select(entry => entry.Subject).ToArray();
        return ([.. actual.Except(listed, StringComparer.Ordinal)], [.. listed.Except(actual, StringComparer.Ordinal)]);
    }

    /// <summary>Writes what a rule found when GUARDRAILS_REPORT names a folder, so that a person can read the current state.</summary>
    private static void Record(string rule, string[] actual)
    {
        if (Environment.GetEnvironmentVariable("GUARDRAILS_REPORT") is { Length: > 0 } folder)
            File.WriteAllLines(Path.Combine(folder, rule + ".txt"), actual);
    }
}

public sealed class KnownViolationsTests
{
    private static readonly KnownViolations.Entry[] Known = [new("A0", "old", "#1", "reason")];

    [Fact]
    public void A_new_violation_is_reported() =>
        KnownViolations.Compare("A0", ["old", "new"], Known).Added.Should().Equal("new");

    [Fact]
    public void A_resolved_entry_is_reported() =>
        KnownViolations.Compare("A0", [], Known).Resolved.Should().Equal("old");

    [Fact]
    public void An_entry_of_another_rule_does_not_excuse_a_violation() =>
        KnownViolations.Compare("A1", ["old"], Known).Added.Should().Equal("old");

    [Theory]
    [InlineData("A0 | subject | reason without an issue")]
    [InlineData("A0 | subject | later | reason")]
    [InlineData("A0 | subject | #1 | ")]
    public void An_entry_needs_an_issue_and_a_reason(string line) =>
        FluentActions.Invoking(() => KnownViolations.Parse([line])).Should().Throw<FormatException>();

    [Fact]
    public void Every_entry_belongs_to_a_rule_that_runs()
    {
        string[] rules = [.. CompositionGuardrails.Rules, ApiContractGuardrail.Rule, .. AccessGuardrails.Rules];
        KnownViolations.Read().Select(entry => entry.Rule).Distinct().Should().BeSubsetOf(rules);
    }
}
