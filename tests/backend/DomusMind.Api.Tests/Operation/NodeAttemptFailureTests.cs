using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

[SupportedOSPlatform("linux")]
public sealed class NodeAttemptFailureTests
{
    [Theory]
    [InlineData(NodeExecutionProtocol.Profile, "executor_unavailable")]
    [InlineData(RepositoryPreparationProtocol.Profile, "preparation_tests_unverified")]
    [InlineData(NodeExecutionProtocol.Profile, "engine_exit")]
    [InlineData(RepositoryPreparationProtocol.Profile, "engine_json_invalid")]
    [InlineData(NodeExecutionProtocol.Profile, "unrecognised PRIVATE-CONTENT")]
    [InlineData(RepositoryPreparationProtocol.Profile, "unrecognised PRIVATE-CONTENT")]
    public async Task Node_logs_only_known_failure_codes_with_the_execution_identity(string profile, string code)
    {
        if (!OperatingSystem.IsLinux()) return;
        var body = JsonSerializer.Serialize(new LocalEngineResult(false, "PRIVATE-INTERPRETATION", code, 99, "PRIVATE-SHAPE"),
            LocalExecutionJson.Default.LocalEngineResult);
        await using var fixture = new NodeAttemptFixture(profile, "Failed", body);
        await fixture.RunAsync();
        var line = fixture.Logs.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(text => JsonDocument.Parse(text)).Single(doc => doc.RootElement.GetProperty("eventId").GetInt32() == 5308);
        using (line)
        {
            line.RootElement.GetProperty("executionId").GetGuid().Should().Be(fixture.Offer.ExecutionId);
            line.RootElement.GetProperty("reasonCode").GetString().Should().Be(code.StartsWith("unrecognised", StringComparison.Ordinal) ? "execution_unknown" : code);
        }
        fixture.Logs.ToString().Should().NotContain("PRIVATE-").And.NotContain("unrecognised");
        fixture.Events.Last().State.Should().Be("Failed");
        fixture.HelperRequests.Should().NotContain("recover");
    }
}
