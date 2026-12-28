using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DomusMind.Node.Tests.Support;

/// <summary>A certificate authority generated at runtime. Nothing is stored in the repository.</summary>
internal sealed class TestCa : IDisposable
{
    private readonly X509Certificate2 _root;

    private TestCa(X509Certificate2 root) => _root = root;

    public X509Certificate2 Certificate => X509CertificateLoader.LoadCertificate(_root.RawData);

    public static TestCa Create(string name)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        var self = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(3650));
        return new TestCa(X509CertificateLoader.LoadPkcs12(self.Export(X509ContentType.Pfx), null));
    }

    public X509Certificate2 IssueServer() => Issue("CN=core.example.test", "1.3.6.1.5.5.7.3.1", withAddresses: true, TimeSpan.FromDays(90));

    public X509Certificate2 IssueClient(string name, TimeSpan? lifetime = null) =>
        Issue($"CN={name}", "1.3.6.1.5.5.7.3.2", withAddresses: false, lifetime ?? TimeSpan.FromDays(90));

    private X509Certificate2 Issue(string subject, string usage, bool withAddresses, TimeSpan lifetime)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(usage)], false));
        if (withAddresses)
        {
            var names = new SubjectAlternativeNameBuilder();
            names.AddIpAddress(IPAddress.Loopback);
            names.AddDnsName("localhost");
            request.CertificateExtensions.Add(names.Build());
        }

        var serial = RandomNumberGenerator.GetBytes(8);
        using var signed = request.Create(_root, DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.Add(lifetime), serial);
        using var withKey = signed.CopyWithPrivateKey(key);
        return X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pfx), null);
    }

    public void Dispose() => _root.Dispose();
}

internal static class PemFiles
{
    public static void WriteCertificate(string path, X509Certificate2 certificate) =>
        File.WriteAllText(path, certificate.ExportCertificatePem());

    public static void WriteKey(string path, X509Certificate2 certificate) =>
        File.WriteAllText(path, certificate.GetECDsaPrivateKey()!.ExportPkcs8PrivateKeyPem());
}
