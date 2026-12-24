using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

public sealed partial class SuppressionPolicyTests
{
    private static string RegisterPath => Path.Combine(RepositoryPaths.ArchitectureData, "suppressions.md");

    // Register row: | rule | location | reason | owner | review date (yyyy-MM-dd) |
    [GeneratedRegex(@"^\|\s*(DMARCH\d{3})\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*([^|]+?)\s*\|\s*(\d{4}-\d{2}-\d{2})\s*\|\s*$", RegexOptions.Multiline)]
    private static partial Regex RowPattern();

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
    public void Every_in_source_suppression_has_a_register_row_with_reason_owner_and_review_date()
    {
        var register = File.ReadAllText(RegisterPath);
        var attribute = new Regex(@"SuppressMessage\(\s*""[^""]*""\s*,\s*""(DMARCH\d{3})[^""]*""", RegexOptions.CultureInvariant);

        var missing = RepositoryPaths.SourceFiles(RepositoryPaths.Backend)
            .SelectMany(f => attribute.Matches(File.ReadAllText(f)).Select(m => (File: f, Rule: m.Groups[1].Value)))
            .Where(s => !register.Contains(Path.GetFileName(s.File), StringComparison.Ordinal))
            .Select(s => $"{s.Rule} in {Path.GetRelativePath(RepositoryPaths.Root, s.File)}")
            .ToArray();

        missing.Should().BeEmpty();
    }

    [Fact]
    public void No_blanket_suppression_of_DMARCH_rules_in_project_or_editorconfig_files()
    {
        var files = Directory.EnumerateFiles(RepositoryPaths.Root, "*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".csproj") || f.EndsWith(".props") || f.EndsWith(".targets") || f.EndsWith(".editorconfig") || f.EndsWith(".globalconfig"))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}.claude{Path.DirectorySeparatorChar}"));

        var offenders = new List<string>();
        foreach (var file in files)
        {
            foreach (var line in File.ReadLines(file))
            {
                var downgrade = line.Contains("dotnet_diagnostic.DMARCH", StringComparison.Ordinal)
                    && !line.Contains("= error", StringComparison.OrdinalIgnoreCase)
                    && !line.Contains("=error", StringComparison.OrdinalIgnoreCase);
                var noWarn = (line.Contains("NoWarn", StringComparison.Ordinal) || line.Contains("WarningsNotAsErrors", StringComparison.Ordinal))
                    && line.Contains("DMARCH", StringComparison.Ordinal);
                if (downgrade || noWarn)
                {
                    offenders.Add($"{Path.GetRelativePath(RepositoryPaths.Root, file)}: {line.Trim()}");
                }
            }
        }

        offenders.Should().BeEmpty();
    }
}
