using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DomusMind.Modules.Operation;

/// <summary>Trust of node certificates: chain to the operator's anchor only (the system store is not consulted) and map by SHA-256 fingerprint.</summary>
internal static class NodeTrust
{
    private const string ClientAuthentication = "1.3.6.1.5.5.7.3.2";

    /// <summary>Upper-case hex SHA-256 of the certificate, the key a node is bound to.</summary>
    public static string Fingerprint(X509Certificate2 certificate) => certificate.GetCertHashString(HashAlgorithmName.SHA256);

    /// <summary>True when the certificate is time-valid, usable for client authentication and chains to the anchor.</summary>
    public static bool ChainsToAnchor(X509Certificate2 certificate, X509Certificate2 anchor)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(anchor);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid(ClientAuthentication));
        if (!chain.Build(certificate) || chain.ChainElements.Count == 0)
        {
            return false;
        }

        var root = chain.ChainElements[^1].Certificate;
        return root.RawData.AsSpan().SequenceEqual(anchor.RawData);
    }
}
