using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

public sealed class RepositoryApplicationTests
{
    [Fact]
    public void Only_one_observed_modification_with_witnessed_successful_tests_is_eligible()
    {
        var source = RepositorySnapshotTests.Source();
        var now = DateTimeOffset.UtcNow;
        var files = source.Files.Select(f => f.Path == "src/example.js" ? f with { Content = "export const value = 2;\n" } : f).ToArray();
        var test = new PreparationTestObservation(source.TestRecipeSha256, "exited", 0, now, now.AddSeconds(1), new string('a', 64), RepositoryPreparationProtocol.TestCommand);
        RepositoryPreparationArtifact Capture(RepositorySourceFile[] actual, PreparationTestObservation observed) =>
            RepositoryArtifact.Capture(Guid.NewGuid(), source, RepositorySnapshot.Digest(source), actual, observed, "Unverified engine claim");
        RepositoryApplicationRules.Eligible(Capture(files, test)).Should().BeTrue();
        RepositoryApplicationRules.Eligible(Capture(source.Files, test)).Should().BeFalse("an empty change is not an application");
        RepositoryApplicationRules.Eligible(Capture([.. files, new("src/new.js", "new")], test)).Should().BeFalse();
        RepositoryApplicationRules.Eligible(Capture([files[0]], test)).Should().BeFalse("deletion and multi-file changes are unsupported");
        RepositoryApplicationRules.Eligible(Capture(files, test with { ExitCode = 1 })).Should().BeFalse();
        RepositoryApplicationRules.Eligible(Capture(files, new(source.TestRecipeSha256, "not-run", null, null, null, null))).Should().BeFalse();
    }

    [Fact]
    public void Application_success_requires_the_observed_after_state_and_base_and_a_finished_operation()
    {
        var r = new RepositoryApplicationReceipt(1, Guid.NewGuid(), 1, Guid.NewGuid(), new string('a', 64), Guid.NewGuid(),
            Guid.NewGuid(), new string('b', 40), "src/example.js", new string('c', 64), new string('d', 64),
            new string('d', 64), new string('b', 40), "applied", true, DateTimeOffset.UtcNow);
        RepositoryApplicationRules.Receipt(r).Should().BeTrue();
        RepositoryApplicationRules.Receipt(r with { ObservedSha256 = r.BeforeSha256 }).Should().BeFalse();
        RepositoryApplicationRules.Receipt(r with { ObservedBaseRevision = new string('e', 40) }).Should().BeFalse();
        RepositoryApplicationRules.Receipt(r with { OperationFinished = false }).Should().BeFalse();
        RepositoryApplicationRules.Receipt(r with { Outcome = "unknown", OperationFinished = false, ObservedSha256 = null }).Should().BeTrue();
    }

    [Fact]
    public void The_closed_application_binding_contains_no_host_path_executable_command_or_source_body()
    {
        var binding = new RepositoryApplicationBinding(Guid.NewGuid(), new string('a', 64), Guid.NewGuid(), Guid.NewGuid(),
            new string('b', 64), new string('c', 64), new string('d', 64));
        var json = JsonSerializer.Serialize(binding, RepositoryApplicationJson.Default.RepositoryApplicationBinding);
        json.ToLowerInvariant().Should().NotContain("path").And.NotContain("command").And.NotContain("content");
        Action injected = () => JsonSerializer.Deserialize(json[..^1] + ",\"path\":\"/etc/forbidden\"}",
            RepositoryApplicationJson.Default.RepositoryApplicationBinding);
        injected.Should().Throw<JsonException>();
    }
}
