using System.Security.Cryptography;
using System.Text;
using DomusMind.Node.Policy;

namespace DomusMind.Node.Tests.Policy;

public sealed class PolicyLoaderTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("node-policy-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string Write(string json)
    {
        var path = Path.Combine(_dir, "policy.json");
        File.WriteAllText(path, json);
        return path;
    }

    private const string Valid = """
        {"version":"3","readings":[{"id":"service-state","arguments":{"unit":"media-sync.service"}},{"id":"uptime"}],
         "actions":[{"id":"restart-service","arguments":{"unit":"media-sync.service"}}]}
        """;

    [Fact]
    public void A_valid_policy_loads_and_reports_version_and_hash_of_the_file_bytes()
    {
        var path = Write(Valid);

        var state = PolicyLoader.Load(path);

        state.Policy.Should().NotBeNull();
        state.Info.Version.Should().Be("3");
        state.Info.Hash.Should().Be(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Valid))));
    }

    [Fact]
    public void The_reported_info_never_contains_policy_contents()
    {
        var state = PolicyLoader.Load(Write(Valid));

        var reported = state.Info.ToString();
        reported.Should().NotContain("media-sync").And.NotContain("restart-service");
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{"version":"1","readings":[],"actions":[],"extra":true}""")]
    [InlineData("""{"version":"1","readings":[{"id":"shell","arguments":{}}],"actions":[]}""")]
    [InlineData("""{"version":"1","readings":[],"actions":[{"id":"service-state"}]}""")]
    [InlineData("""{"version":"1","readings":[],"actions":[{"id":"restart-service","arguments":{"unit":"a.service","force":"1"}}]}""")]
    [InlineData("""{"version":"1","readings":[],"actions":[{"id":"restart-service"}]}""")]
    [InlineData("""{"version":"","readings":[],"actions":[]}""")]
    public void A_malformed_or_invalid_policy_gives_no_policy(string json)
    {
        var state = PolicyLoader.Load(Write(json));

        state.Policy.Should().BeNull();
        state.Info.Version.Should().Be(PolicyState.Unavailable);
    }

    [Fact]
    public void An_unreadable_policy_gives_no_policy_and_no_hash()
    {
        var state = PolicyLoader.Load(Path.Combine(_dir, "missing.json"));

        state.Policy.Should().BeNull();
        state.Info.Hash.Should().BeEmpty();
    }
}
