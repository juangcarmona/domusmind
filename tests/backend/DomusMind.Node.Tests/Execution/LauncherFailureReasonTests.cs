using System.Runtime.Versioning;
using DomusMind.Node.Executor;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class LauncherFailureReasonTests
{
    [Theory]
    [InlineData("Refused", "executor_unavailable", "executor_unavailable")]
    [InlineData("Failed", "preparation_tests_unverified", "preparation_tests_unverified")]
    [InlineData("Unknown", "executor_unavailable", "executor_unavailable")]
    [InlineData("Failed", "engine_failed", "engine_failed")]
    [InlineData("Unknown", null, "execution_unknown")]
    [InlineData("Cancelled", "executor_unavailable", "execution_cancelled")]
    public void Terminal_failure_keeps_the_observed_reason_unless_cancellation_supersedes_it(string state, string? original, string expected) =>
        LauncherSession.TerminalFailureCode(state, original).Should().Be(expected);
}
