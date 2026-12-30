using System.Runtime.Versioning;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Node.Protocol;

namespace DomusMind.Api.Tests.Operation;

[SupportedOSPlatform("linux")]
public sealed class NodeApplicationRecoveryTests
{
    [Fact]
    public async Task Recovered_helper_refusal_confirms_stop_but_Core_conservatively_retains_unknown()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var fixture = new NodeAttemptFixture(RepositoryApplicationProtocol.Profile, "Refused", null);
        await fixture.RecoverApplicationAsync();
        fixture.HelperRequests.Should().Equal("recover");
        fixture.Events.Should().BeEmpty("recovery sends stop evidence, not a fresh terminal event");
        fixture.Execution.State.Should().Be(ExecutionState.Unknown);
        fixture.Execution.ProcessStopped.Should().BeTrue();
        fixture.Execution.Claim(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(15)).Should().BeFalse();
    }
}
