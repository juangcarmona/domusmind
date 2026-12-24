using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

public sealed partial class LoggerMessageEventIdTests
{
    [GeneratedRegex(@"\[\s*LoggerMessage\s*\(\s*(?:EventId\s*=\s*)?(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex EventIdPattern();

    [Fact]
    public void LoggerMessage_event_ids_are_unique_across_the_solution()
    {
        var duplicates = RepositoryPaths.SourceFiles(RepositoryPaths.Root)
            .SelectMany(file => EventIdPattern().Matches(File.ReadAllText(file))
                .Select(m => (Id: int.Parse(m.Groups[1].Value), File: Path.GetRelativePath(RepositoryPaths.Root, file))))
            .GroupBy(x => x.Id)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(x => x.File))}")
            .ToArray();

        duplicates.Should().BeEmpty();
    }

    [Fact]
    public void Event_id_scan_recognises_the_attribute_forms()
    {
        var sample = "[LoggerMessage(EventId = 1001, Level = LogLevel.Information)] [LoggerMessage(1002, LogLevel.Warning, \"x\")]";
        EventIdPattern().Matches(sample).Select(m => m.Groups[1].Value).Should().Equal("1001", "1002");
    }
}
