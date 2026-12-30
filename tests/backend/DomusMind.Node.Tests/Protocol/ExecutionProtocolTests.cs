using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Protocol;

public sealed class ExecutionProtocolTests
{
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"protocolVersion\":1,\"profile\":\"suricata-evidence-v1\"}")]
    [InlineData("{\"protocolVersion\":1,\"profile\":\"suricata-evidence-v1\",\"engineVersion\":\"2.1.0\",\"command\":\"anything\"}")]
    public void Missing_authority_fields_and_extra_command_fields_are_not_a_valid_poll(string json)
    {
        var read = () => JsonSerializer.Deserialize(json, NodeExecutionJson.Default.NodeExecutionPoll);
        read.Should().Throw<JsonException>();
    }

    [Theory]
    [InlineData(0, "suricata-evidence-v1", "2.1.0")]
    [InlineData(2, "suricata-evidence-v1", "2.1.0")]
    [InlineData(1, "repository-preparation", "2.1.0")]
    [InlineData(1, "suricata-evidence-v1", "latest")]
    [InlineData(1, "suricata-evidence-v1", "2.1.1")]
    public void A_different_protocol_profile_or_engine_is_not_silently_substituted(int version, string profile, string engine)
    {
        NodeExecutionProtocol.Supports(new(version, profile, engine)).Should().BeFalse();
    }

    [Fact]
    public void Only_the_qualified_version_is_supported()
    {
        NodeExecutionProtocol.Supports(new(1, "suricata-evidence-v1", "2.1.0")).Should().BeTrue();
        NodeExecutionProtocol.EngineSha256.Should().MatchRegex("^[a-f0-9]{64}$");
    }

    [Fact]
    public void Source_generated_delivery_preserves_identity_lease_and_untrusted_instruction_as_data()
    {
        var deadline = new DateTimeOffset(2026, 12, 30, 8, 0, 0, TimeSpan.Zero);
        var offer = new NodeExecutionOffer(Guid.NewGuid(), 3, Guid.NewGuid(), NodeExecutionProtocol.Profile,
            NodeExecutionProtocol.EngineVersion, new string('b', 64), "Question; $(not a shell argument)", deadline.AddSeconds(-10), deadline);
        var delivery = new NodeExecutionDelivery(1, offer);
        var json = JsonSerializer.Serialize(delivery, NodeExecutionJson.Default.NodeExecutionDelivery);

        JsonSerializer.Deserialize(json, NodeExecutionJson.Default.NodeExecutionDelivery).Should().Be(delivery);
    }
}
