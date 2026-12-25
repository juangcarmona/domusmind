using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace DomusMind.Node.Identity;

/// <summary>
/// Decides whether the core's server certificate is acceptable: it must chain to the configured trust anchor and match the
/// address. The system trust store plays no part (ADR-0019). Revocation is not checked: the node cannot reach a responder
/// and the core refuses certificates it has disabled.
/// </summary>
public static class AnchorValidator
{
    public static bool Validate(X509Certificate2? certificate, X509Chain? chain, SslPolicyErrors errors, X509Certificate2 anchor)
    {
        if (certificate is null || (errors & (SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateNotAvailable)) != 0)
        {
            return false;
        }

        using var own = new X509Chain();
        own.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        own.ChainPolicy.CustomTrustStore.Add(anchor);
        own.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        if (chain is not null)
        {
            foreach (var element in chain.ChainElements)
            {
                own.ChainPolicy.ExtraStore.Add(element.Certificate);
            }
        }

        return own.Build(certificate);
    }
}

/// <summary>The machine's certificate and key, and the trust anchor for the core. Loaded once from the configured paths.</summary>
public sealed class NodeIdentity : IDisposable
{
    private readonly X509Certificate2 _certificate;
    private readonly X509Certificate2 _anchor;

    private NodeIdentity(X509Certificate2 certificate, X509Certificate2 anchor)
    {
        _certificate = certificate;
        _anchor = anchor;
    }

    public X509Certificate2 Certificate => _certificate;

    /// <summary>Throws <see cref="System.Security.Cryptography.CryptographicException"/> or <see cref="IOException"/> when a file cannot be used.</summary>
    public static NodeIdentity Load(NodeConfig config)
    {
        var certificate = X509Certificate2.CreateFromPemFile(config.CertificatePath, config.PrivateKeyPath);
        var anchor = X509Certificate2.CreateFromPem(File.ReadAllText(config.TrustAnchorPath));
        return new NodeIdentity(certificate, anchor);
    }

    public double ExpiryDays(TimeProvider clock) => (_certificate.NotAfter.ToUniversalTime() - clock.GetUtcNow()).TotalDays;

    public SocketsHttpHandler CreateHandler()
    {
        var handler = new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(10), PooledConnectionLifetime = TimeSpan.FromMinutes(5) };
        handler.SslOptions.ClientCertificates = [_certificate];
        handler.SslOptions.RemoteCertificateValidationCallback = (_, certificate, chain, errors) =>
            AnchorValidator.Validate(certificate is null ? null : X509CertificateLoader.LoadCertificate(certificate.GetRawCertData()), chain, errors, _anchor);
        return handler;
    }

    public void Dispose()
    {
        _certificate.Dispose();
        _anchor.Dispose();
    }
}
