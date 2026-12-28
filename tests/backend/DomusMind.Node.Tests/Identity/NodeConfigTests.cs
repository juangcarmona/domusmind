using DomusMind.Node.Identity;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Identity;

public sealed class NodeConfigTests
{
    [Fact]
    public void A_complete_file_loads()
    {
        using var ca = TestCa.Create("Test Operator CA");
        using var client = ca.IssueClient("node-a");
        using var files = new NodeFiles(ca.Certificate, client, "https://core.example.test");

        var config = NodeConfigLoader.Load(files.ConfigPath);

        config.Should().NotBeNull();
        config!.NodeName.Should().Be("node-a");
        config.CoreUrl.Should().Be("https://core.example.test");
    }

    [Fact]
    public void A_missing_unreadable_or_unknown_field_file_gives_no_config()
    {
        var directory = Path.Combine(Path.GetTempPath(), "domusmind-node-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var extra = Path.Combine(directory, "extra.json");
        File.WriteAllText(extra, """{"nodeName":"n","coreUrl":"https://c","trustAnchorPath":"a","certificatePath":"c","privateKeyPath":"k","policyPath":"p","stateDirectory":"s","metricsDirectory":"m","shell":"sh"}""");
        var broken = Path.Combine(directory, "broken.json");
        File.WriteAllText(broken, "{");

        NodeConfigLoader.Load(Path.Combine(directory, "absent.json")).Should().BeNull();
        NodeConfigLoader.Load(extra).Should().BeNull();
        NodeConfigLoader.Load(broken).Should().BeNull();
    }

    [Fact]
    public void A_core_address_that_is_not_https_is_refused()
    {
        using var ca = TestCa.Create("Test Operator CA");
        using var client = ca.IssueClient("node-a");
        using var files = new NodeFiles(ca.Certificate, client, "http://core.example.test");

        NodeConfigLoader.Load(files.ConfigPath).Should().BeNull();
    }
}
