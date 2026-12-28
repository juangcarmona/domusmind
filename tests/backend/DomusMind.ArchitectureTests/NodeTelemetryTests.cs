namespace DomusMind.ArchitectureTests;

public sealed class NodeTelemetryTests
{
    [Fact]
    public void The_node_logs_through_logger_message_with_unique_event_ids_in_its_own_range()
    {
        var files = RepositoryPaths.SourceFiles(Path.Combine(RepositoryPaths.Root, "src", "backend", "DomusMind.Node")).ToArray();
        var ids = files.SelectMany(f => LoggerMessageEventIdTests.EventIds(File.ReadAllText(f))).ToArray();

        ids.Should().NotBeEmpty("the scan must find the node's log methods, or this test is vacuous");
        ids.Length.Should().BeGreaterThanOrEqualTo(4);
        ids.Should().OnlyHaveUniqueItems();
        ids.Should().OnlyContain(id => id >= 5300 && id < 5400);
    }
}
