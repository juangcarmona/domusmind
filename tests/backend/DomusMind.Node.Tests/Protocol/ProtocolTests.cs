using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Protocol;

public sealed class ProtocolTests
{
    [Fact]
    public void The_catalogue_is_closed_to_seven_readings_and_two_actions()
    {
        NodeCatalogue.Readings.Should().BeEquivalentTo("service-state", "uptime", "disk", "memory", "load", "recipe-list", "recipe-plan");
        NodeCatalogue.Actions.Should().BeEquivalentTo("restart-service", "recipe-apply");
        NodeCatalogue.Readings.Intersect(NodeCatalogue.Actions).Should().BeEmpty();
    }

    [Fact]
    public void Each_catalogue_entry_names_the_arguments_it_accepts()
    {
        NodeCatalogue.ArgumentNames(NodeCatalogue.ServiceState).Should().Equal("unit");
        NodeCatalogue.ArgumentNames(NodeCatalogue.RestartService).Should().Equal("unit");
        NodeCatalogue.ArgumentNames(NodeCatalogue.Disk).Should().Equal("mount");
        NodeCatalogue.ArgumentNames(NodeCatalogue.Uptime).Should().BeEmpty();
        NodeCatalogue.ArgumentNames("anything-else").Should().BeEmpty();
    }

    [Fact]
    public void A_request_round_trips_through_source_generated_json()
    {
        var request = new NodeRequest("r1", "k1", NodeCatalogue.RestartService, new() { ["unit"] = "a.service" });

        var json = JsonSerializer.Serialize(request, NodeProtocolJson.Default.NodeRequest);
        var back = JsonSerializer.Deserialize(json, NodeProtocolJson.Default.NodeRequest);

        json.Should().Contain("\"capabilityId\"");
        back.Should().BeEquivalentTo(request);
    }

    [Fact]
    public void A_result_round_trips_with_a_string_status()
    {
        var result = new NodeResult("r1", "k1", NodeResultStatus.Unknown, "unconfirmed", new() { ["state"] = "active" },
            "node:test-node/service-state", new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero), new PolicyInfo("3", "ab12"));

        var json = JsonSerializer.Serialize(result, NodeProtocolJson.Default.NodeResult);
        var back = JsonSerializer.Deserialize(json, NodeProtocolJson.Default.NodeResult);

        json.Should().Contain("\"status\":\"Unknown\"");
        back.Should().BeEquivalentTo(result);
    }

    [Fact]
    public void A_request_with_an_extra_field_does_not_parse()
    {
        const string json = """{"requestId":"r1","idempotencyKey":"k1","capabilityId":"uptime","arguments":{},"command":"id"}""";

        var act = () => JsonSerializer.Deserialize(json, NodeProtocolJson.Default.NodeRequest);

        act.Should().Throw<JsonException>();
    }
}
