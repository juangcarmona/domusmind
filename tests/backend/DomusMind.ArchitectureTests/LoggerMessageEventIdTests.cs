using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

public sealed partial class LoggerMessageEventIdTests
{
    [GeneratedRegex(@"\[\s*LoggerMessage\s*\(([^)]*)\)", RegexOptions.CultureInvariant)]
    private static partial Regex AttributePattern();

    [GeneratedRegex(@"EventId\s*=\s*(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex NamedEventId();

    [GeneratedRegex(@"^\s*(\d+)\s*(?:,|$)", RegexOptions.CultureInvariant)]
    private static partial Regex PositionalEventId();

    internal static IEnumerable<int> EventIds(string source)
    {
        foreach (Match attribute in AttributePattern().Matches(source))
        {
            var arguments = attribute.Groups[1].Value;
            var named = NamedEventId().Match(arguments);
            var id = named.Success ? named : PositionalEventId().Match(arguments);
            if (id.Success)
            {
                yield return int.Parse(id.Groups[1].Value);
            }
        }
    }

    [Fact]
    public void LoggerMessage_event_ids_are_unique_across_the_solution()
    {
        var duplicates = RepositoryPaths.RepositorySourceFiles()
            .SelectMany(file => EventIds(File.ReadAllText(file)).Select(id => (Id: id, File: Path.GetRelativePath(RepositoryPaths.Root, file))))
            .GroupBy(x => x.Id)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(x => x.File))}")
            .ToArray();

        duplicates.Should().BeEmpty();
    }

    [Fact]
    public void Event_id_scan_recognises_the_attribute_forms()
    {
        var sample = "[LoggerMessage(EventId = 1001, Level = LogLevel.Information)] [LoggerMessage(1002, LogLevel.Warning, \"x\")] "
                   + "[LoggerMessage(Level = LogLevel.Error, EventId = 1003)] [LoggerMessage(Level = LogLevel.Error)]";
        EventIds(sample).Should().Equal(1001, 1002, 1003);
    }
}
