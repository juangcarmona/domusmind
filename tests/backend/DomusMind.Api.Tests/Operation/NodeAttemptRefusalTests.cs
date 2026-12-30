using System.Runtime.Versioning;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

[SupportedOSPlatform("linux")]
public sealed class NodeAttemptRefusalTests
{
    [Theory]
    [InlineData(NodeExecutionProtocol.Profile)]
    [InlineData(RepositoryPreparationProtocol.Profile)]
    [InlineData(RepositoryApplicationProtocol.Profile)]
    public async Task Helper_refusal_after_starting_is_a_known_failure_accepted_by_Core(string profile)
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var fixture = new NodeAttemptFixture(profile, "Refused", null);
        await fixture.RunAsync();
        fixture.Events.Select(e => e.State).Should().Equal("Starting", "Failed");
        fixture.Execution.State.Should().Be(ExecutionState.Failed);
        fixture.Execution.ProcessStopped.Should().BeTrue();
        fixture.Execution.LastSequence.Should().Be(2);
        fixture.Execution.Progress.Should().HaveCount(2);
        fixture.HelperRequests.Should().NotContain("recover");
        fixture.Execution.Claim(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(15)).Should().BeFalse();
    }
}
