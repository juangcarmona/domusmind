using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

public sealed partial class SuppressionPolicyTests
{
    private static string RegisterPath => Path.Combine(RepositoryPaths.ArchitectureData, "suppressions.md");

    // Register row: | rule | location | reason | owner | review date (yyyy-MM-dd) |
    [GeneratedRegex(@"^\|\s*(DMARCH\d{3})\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*(\d{4}-\d{2}-\d{2})\s*\|\s*$", RegexOptions.Multiline)]
    private static partial Regex RowPattern();

    [GeneratedRegex(@"#[ \t]*pragma[ \t]+warning[ \t]+(?:disable|restore)(?:[^\r\n]*DMARCH|[ \t]*(?://[^\r\n]*)?(?=\r|\n|$))", RegexOptions.CultureInvariant)]
    private static partial Regex PragmaPattern();

    // [SuppressMessage("Category", "DMARCH001...", ..., Justification = "...")] up to the closing parenthesis of the attribute.
    [GeneratedRegex(@"(?<assembly>(?:assembly|module)\s*:\s*)?SuppressMessage\(\s*""[^""]*""\s*,\s*""(?<rule>DMARCH\d{3})[^""]*""(?<rest>[^\]]*)\)\s*\]", RegexOptions.CultureInvariant)]
    private static partial Regex AttributePattern();

    [GeneratedRegex(@"Justification\s*=\s*""(?<text>[^""]*)""", RegexOptions.CultureInvariant)]
    private static partial Regex JustificationPattern();

    internal sealed record InSourceSuppression(string Rule, bool AssemblyLevel, string Justification);

    internal static bool HasPragma(string source) => PragmaPattern().IsMatch(source);

    internal static InSourceSuppression[] Attributes(string source) =>
        AttributePattern().Matches(source)
            .Select(m => new InSourceSuppression(
                m.Groups["rule"].Value,
                m.Groups["assembly"].Success,
                JustificationPattern().Match(m.Groups["rest"].Value).Groups["text"].Value))
            .ToArray();

    /// <summary>A configuration line that lowers a DMARCH rule or the whole DomusMind.Architecture category.</summary>
    internal static bool IsDowngrade(string line)
    {
        var text = line.Trim();
        if (text.StartsWith('#') || text.StartsWith(';') || text.StartsWith("<!--"))
        {
            return false;
        }

        var setsError = Regex.IsMatch(text, @"=\s*error\b", RegexOptions.IgnoreCase);
        var targetsRule = text.Contains("dotnet_diagnostic.DMARCH", StringComparison.Ordinal);
        var targetsCategory = text.StartsWith("dotnet_analyzer_diagnostic", StringComparison.Ordinal)
            && (text.Contains("DomusMind", StringComparison.Ordinal) || text.Contains("Architecture", StringComparison.OrdinalIgnoreCase));
        var targetsEverything = Regex.IsMatch(text, @"^dotnet_(analyzer_)?diagnostic\.severity\s*=");
        var noWarn = (text.Contains("NoWarn", StringComparison.Ordinal) || text.Contains("WarningsNotAsErrors", StringComparison.Ordinal))
            && text.Contains("DMARCH", StringComparison.Ordinal);

        return noWarn || ((targetsRule || targetsCategory || targetsEverything) && !setsError);
    }

    private static string[] ConfigurationFiles() =>
        Directory.EnumerateFiles(RepositoryPaths.Root, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".csproj") || f.EndsWith(".props") || f.EndsWith(".targets") || f.EndsWith(".editorconfig") || f.EndsWith(".globalconfig") || f.EndsWith(".ruleset"))
            .Where(f => !RepositoryPaths.IsExcluded(f))
            .ToArray();

    [Fact]
    public void Suppression_register_is_checked_in()
    {
        File.Exists(RegisterPath).Should().BeTrue("architecture/suppressions.md lists every DMARCH suppression");
    }

    [Fact]
    public void No_suppression_is_past_its_review_date()
    {
        var text = File.ReadAllText(RegisterPath);
        var expired = RowPattern().Matches(text)
            .Where(m => DateOnly.Parse(m.Groups[5].Value) < DateOnly.FromDateTime(DateTime.UtcNow))
            .Select(m => $"{m.Groups[1].Value} {m.Groups[2].Value} (review {m.Groups[5].Value})")
            .ToArray();

        expired.Should().BeEmpty();
    }

    [Fact]
    public void No_DMARCH_pragma_suppression_exists()
    {
        var offenders = RepositoryPaths.RepositorySourceFiles()
            .Where(f => !f.EndsWith("SuppressionPolicyTests.cs", StringComparison.Ordinal))
            .Where(f => HasPragma(File.ReadAllText(f)))
            .Select(f => Path.GetRelativePath(RepositoryPaths.Root, f))
            .ToArray();

        offenders.Should().BeEmpty("a DMARCH suppression is a [SuppressMessage] on one type or member, with a register row");
    }

    [Fact]
    public void Every_in_source_suppression_is_on_a_type_or_member_and_matches_a_register_row()
    {
        var register = File.ReadAllText(RegisterPath);
        var rows = RowPattern().Matches(register)
            .Select(m => (Rule: m.Groups[1].Value, Location: m.Groups[2].Value, Owner: m.Groups[4].Value, Date: m.Groups[5].Value))
            .ToArray();

        var problems = new List<string>();
        foreach (var file in RepositoryPaths.RepositorySourceFiles().Where(f => !f.EndsWith("SuppressionPolicyTests.cs", StringComparison.Ordinal)))
        {
            foreach (var suppression in Attributes(File.ReadAllText(file)))
            {
                var name = Path.GetFileName(file);
                var where = $"{suppression.Rule} in {Path.GetRelativePath(RepositoryPaths.Root, file)}";
                if (suppression.AssemblyLevel)
                {
                    problems.Add($"{where}: assembly or module-level suppression; use the smallest scope");
                    continue;
                }

                var row = rows.FirstOrDefault(r => r.Rule == suppression.Rule && r.Location.Contains(name, StringComparison.Ordinal));
                if (row == default)
                {
                    problems.Add($"{where}: no register row names this rule and file");
                }
                else if (!suppression.Justification.Contains(row.Owner, StringComparison.Ordinal)
                      || !suppression.Justification.Contains(row.Date, StringComparison.Ordinal))
                {
                    problems.Add($"{where}: justification must repeat the register owner '{row.Owner}' and review date {row.Date}");
                }
            }
        }

        problems.Should().BeEmpty();
    }

    [Fact]
    public void No_blanket_suppression_of_DMARCH_rules_in_project_or_editorconfig_files()
    {
        var offenders = ConfigurationFiles()
            .SelectMany(file => File.ReadLines(file).Where(IsDowngrade).Select(line => $"{Path.GetRelativePath(RepositoryPaths.Root, file)}: {line.Trim()}"))
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void Suppression_scan_recognises_every_form()
    {
        HasPragma("#pragma warning disable DMARCH001").Should().BeTrue();
        HasPragma("#pragma warning disable CS1591").Should().BeFalse();
        HasPragma("#pragma warning disable").Should().BeTrue("a bare disable silences every rule");
        HasPragma("#pragma warning disable // all\nclass A {}").Should().BeTrue();
        HasPragma("#pragma warning disable\nclass A {}").Should().BeTrue();
        HasPragma("#pragma warning restore CS1591").Should().BeFalse();

        var scoped = Attributes("[SuppressMessage(\"Design\", \"DMARCH001:x\", Justification = \"why; owner juan; 2027-01-01\")]");
        scoped.Should().ContainSingle().Which.Should().Be(new InSourceSuppression("DMARCH001", false, "why; owner juan; 2027-01-01"));
        Attributes("[module: SuppressMessage(\"Design\", \"DMARCH002\", Justification = \"x\")]").Single().AssemblyLevel.Should().BeTrue();
        Attributes("[assembly: SuppressMessage(\"Design\", \"DMARCH002\", Justification = \"x\")]").Single().AssemblyLevel.Should().BeTrue();

        IsDowngrade("dotnet_diagnostic.DMARCH001.severity = none").Should().BeTrue();
        IsDowngrade("dotnet_diagnostic.DMARCH001.severity = error").Should().BeFalse();
        IsDowngrade("dotnet_analyzer_diagnostic.category-DomusMind.Architecture.severity = none").Should().BeTrue();
        IsDowngrade("dotnet_analyzer_diagnostic.severity = none").Should().BeTrue();
        IsDowngrade("<NoWarn>$(NoWarn);DMARCH001</NoWarn>").Should().BeTrue();
        IsDowngrade("# dotnet_diagnostic.DMARCH001.severity = none").Should().BeFalse();
    }
}
