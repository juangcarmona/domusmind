using System.Security.Cryptography.X509Certificates;
using DomusMind.Node.Identity;

namespace DomusMind.Node.Tests.Support;

/// <summary>A node's configuration and key files in a temporary directory, with the test CA certificate as the trust anchor.</summary>
internal sealed class NodeFiles : IDisposable
{
    public string Directory { get; } = Path.Combine(Path.GetTempPath(), "domusmind-node-" + Guid.NewGuid().ToString("N"));
    public NodeConfig Config { get; }
    public string ConfigPath => Path.Combine(Directory, "node.json");
    public string MetricsDirectory => Config.MetricsDirectory;

    public NodeFiles(X509Certificate2 anchor, X509Certificate2 client, string coreUrl, string? policyJson = null, string nodeName = "node-a")
    {
        System.IO.Directory.CreateDirectory(Directory);
        var anchorPath = Path.Combine(Directory, "core-ca.pem");
        var certPath = Path.Combine(Directory, "node.pem");
        var keyPath = Path.Combine(Directory, "node.key");
        var policyPath = Path.Combine(Directory, "policy.json");
        PemFiles.WriteCertificate(anchorPath, anchor);
        PemFiles.WriteCertificate(certPath, client);
        PemFiles.WriteKey(keyPath, client);
        File.WriteAllText(policyPath, policyJson ?? """{"version":"1","readings":[{"id":"uptime"}],"actions":[]}""");
        Config = new NodeConfig(nodeName, coreUrl, anchorPath, certPath, keyPath, policyPath,
            Path.Combine(Directory, "state"), Path.Combine(Directory, "metrics"));
        File.WriteAllText(ConfigPath, $$"""
            {"nodeName":"{{nodeName}}","coreUrl":"{{coreUrl}}","trustAnchorPath":"{{anchorPath}}","certificatePath":"{{certPath}}",
             "privateKeyPath":"{{keyPath}}","policyPath":"{{policyPath}}","stateDirectory":"{{Config.StateDirectory}}","metricsDirectory":"{{Config.MetricsDirectory}}"}
            """);
    }

    public HttpClient CreateClient()
    {
        var identity = NodeIdentity.Load(Config);
        return new HttpClient(identity.CreateHandler(), disposeHandler: true) { BaseAddress = new Uri(Config.CoreUrl) };
    }

    public void Dispose()
    {
        try
        {
            System.IO.Directory.Delete(Directory, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
