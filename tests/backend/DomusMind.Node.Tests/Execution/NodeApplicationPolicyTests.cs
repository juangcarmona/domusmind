using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Node.Execution;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Execution;

[SupportedOSPlatform("linux")]
public sealed class NodeApplicationPolicyTests
{
    [ApplicationFileFact]
    public void Missing_disabled_wrong_target_or_expanded_policy_never_grants_application()
    {
        var root = Path.Combine("/tmp", "dm662-policy-" + Guid.NewGuid().ToString("N")); ExecutionDirectory.EnsurePrivate(root);
        try
        {
            var path = Path.Combine(root, "application.json");
            NodeApplicationPolicyLoader.Load(path, UnixPeerIdentity.CurrentUserId).Allowed.Should().BeFalse();
            var valid = new NodeApplicationPolicy(1, true, RepositoryApplicationProtocol.Profile, Guid.NewGuid(), RepositoryApplicationProtocol.Operation);
            void Save(NodeApplicationPolicy p)
            {
                File.WriteAllText(path, JsonSerializer.Serialize(p, JsonSerializerOptions.Web));
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            foreach (var invalid in new[] { valid with { Enabled = false }, valid with { TargetId = Guid.Empty },
                valid with { Operation = "shell" }, valid with { Profile = RepositoryPreparationProtocol.Profile } })
            { Save(invalid); NodeApplicationPolicyLoader.Load(path, UnixPeerIdentity.CurrentUserId).Allowed.Should().BeFalse(); }
            Save(valid);
            var admitted = NodeApplicationPolicyLoader.Load(path, UnixPeerIdentity.CurrentUserId);
            admitted.Allowed.Should().BeTrue(); admitted.TargetId.Should().Be(valid.TargetId);
            File.WriteAllText(path, File.ReadAllText(path)[..^1] + ",\"path\":\"/etc/passwd\"}");
            NodeApplicationPolicyLoader.Load(path, UnixPeerIdentity.CurrentUserId).Allowed.Should().BeFalse();
            Save(valid); File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupWrite);
            NodeApplicationPolicyLoader.Load(path, UnixPeerIdentity.CurrentUserId).Allowed.Should().BeFalse();
        }
        finally { Directory.Delete(root, recursive: true); }
    }
}
