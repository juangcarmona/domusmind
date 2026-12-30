using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class NodeExecutionPolicyTests
{
    [LinuxTheory]
    [InlineData("allowed", true)]
    [InlineData("disabled", false)]
    [InlineData("unsupported-engine", false)]
    [InlineData("missing-reading", false)]
    [InlineData("shared-write", false)]
    [InlineData("missing-file", false)]
    public void Execution_requires_its_own_trusted_grant_and_every_original_reading(string scenario, bool allowed)
    {
        var root = Path.Combine("/tmp", "domusmind-660-policy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        try
        {
            var path = Path.Combine(root, "execution.json");
            var policy = new NodeExecutionPolicy(1, scenario != "disabled", NodeExecutionProtocol.Profile,
                scenario == "unsupported-engine" ? "unqualified" : NodeExecutionProtocol.EngineVersion, NodeExecutionProtocol.EngineSha256);
            if (scenario != "missing-file")
            {
                File.WriteAllText(path, JsonSerializer.Serialize(policy, JsonSerializerOptions.Web));
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite
                    | (scenario == "shared-write" ? UnixFileMode.GroupWrite : UnixFileMode.None));
            }
            var readings = new NodePolicy("1", [new(NodeCatalogue.Memory, []), new(NodeCatalogue.Load, []), new(NodeCatalogue.Uptime, [])], []);
            if (scenario == "missing-reading") readings.Readings.RemoveAt(0);
            var state = NodeExecutionPolicyLoader.Load(path, new(readings, new("1", new string('b', 64))), UnixPeerIdentity.CurrentUserId);
            state.Allowed.Should().Be(allowed);
            if (allowed) state.Hash.Should().HaveLength(64);
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private sealed class LinuxTheoryAttribute : TheoryAttribute
    {
        public LinuxTheoryAttribute()
        {
            if (!OperatingSystem.IsLinux()) Skip = "Linux administrator ownership boundary.";
        }
    }
}
