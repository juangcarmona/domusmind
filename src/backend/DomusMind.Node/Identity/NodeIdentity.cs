using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace DomusMind.Node.Identity;

public static class AnchorValidator
{
    public static bool Validate(X509Certificate2? certificate, X509Chain? chain, SslPolicyErrors errors, X509Certificate2 anchor) =>
        throw new NotImplementedException();
}

public sealed class NodeIdentity : IDisposable
{
    public X509Certificate2 Certificate => throw new NotImplementedException();

    public static NodeIdentity Load(NodeConfig config) => throw new NotImplementedException();

    public double ExpiryDays(TimeProvider clock) => throw new NotImplementedException();

    public SocketsHttpHandler CreateHandler() => throw new NotImplementedException();

    public void Dispose()
    {
    }
}
