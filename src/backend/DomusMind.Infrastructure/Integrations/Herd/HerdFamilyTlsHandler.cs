using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DomusMind.Infrastructure.Integrations.Herd;

internal sealed class HerdFamilyTlsHandler(SocketsHttpHandler transport, X509Certificate2 root, X509Certificate2 leaf)
    : DelegatingHandler(transport)
{
    internal static HttpMessageHandler Create(HerdFamilySynthesisOptions options) =>
        Create(options.TrustCertificateFile, options.ClientCertificateFile, options.ClientPrivateKeyFile);

    internal static HttpMessageHandler Create(string trustCertificateFile, string clientCertificateFile, string clientPrivateKeyFile)
    {
        EnsurePrivateFile(trustCertificateFile);
        EnsurePrivateFile(clientCertificateFile);
        EnsurePrivateFile(clientPrivateKeyFile);

        var root = X509Certificate2.CreateFromPem(File.ReadAllText(trustCertificateFile));
        X509Certificate2? leaf = null;
        try
        {
            leaf = X509Certificate2.CreateFromPemFile(clientCertificateFile, clientPrivateKeyFile);
            if (!leaf.HasPrivateKey || !HasUsage(leaf, "1.3.6.1.5.5.7.3.2") ||
                !root.Extensions.OfType<X509BasicConstraintsExtension>().Any(constraints => constraints.CertificateAuthority))
                throw new InvalidDataException("Herd family credentials are not valid for this connection.");

            var transport = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                ConnectTimeout = TimeSpan.FromSeconds(4),
                SslOptions = new SslClientAuthenticationOptions
                {
                    ClientCertificates = [leaf],
                    RemoteCertificateValidationCallback = (_, peer, presented, errors) =>
                        peer is X509Certificate2 certificate && CheckServer(root, certificate, presented, errors),
                },
            };
            return new HerdFamilyTlsHandler(transport, root, leaf);
        }
        catch
        {
            leaf?.Dispose();
            root.Dispose();
            throw;
        }
    }

    private static bool CheckServer(X509Certificate2 root, X509Certificate2 certificate, X509Chain? presented,
        SslPolicyErrors errors)
    {
        // Keep the TLS stack's host-name check. Only replace its public trust store.
        if ((errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != 0 ||
            !HasUsage(certificate, "1.3.6.1.5.5.7.3.1"))
            return false;

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(root);
        chain.ChainPolicy.ApplicationPolicy.Add(new Oid("1.3.6.1.5.5.7.3.1"));
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.DisableCertificateDownloads = true;
        if (presented is not null)
        {
            foreach (var element in presented.ChainElements.Cast<X509ChainElement>().Skip(1))
                chain.ChainPolicy.ExtraStore.Add(element.Certificate);
        }
        return chain.Build(certificate);
    }

    private static bool HasUsage(X509Certificate2 certificate, string oid) =>
        certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>()
            .SelectMany(extension => extension.EnhancedKeyUsages.Cast<Oid>()).Any(usage => usage.Value == oid);

    private static void EnsurePrivateFile(string path)
    {
        if (string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path) || !File.Exists(path) || new FileInfo(path).LinkTarget is not null)
            throw new InvalidDataException("A Herd family certificate file is unavailable.");

        const UnixFileMode other = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
            UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
        if (!OperatingSystem.IsWindows() && (File.GetUnixFileMode(path) & other) != 0)
            throw new InvalidDataException("A Herd family certificate file has broader permissions than allowed.");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        leaf.Dispose();
        root.Dispose();
    }
}
