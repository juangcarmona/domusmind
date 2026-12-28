using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.Tests.Integrations.Herd;

internal sealed class HerdFamilyIntentLoopback(WebApplication app, string directory, X509Certificate2 server) : IAsyncDisposable
{
    public static JsonNode Golden() => JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
        "Integrations", "Herd", "Fixtures", "herd-family-intent-v0.1.json")))!;

    public static async Task<HerdFamilyIntentLoopback> StartAsync(Func<JsonNode, Task<JsonNode>> respond,
        Func<string, JsonNode, Task<JsonNode>>? owl = null)
    {
        var directory = Directory.CreateTempSubdirectory("domus-herd-intent-").FullName;
        using var rootKey = RSA.Create(2048);
        var rootRequest = Request("Synthetic test CA", rootKey);
        rootRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        rootRequest.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign, true));
        var now = DateTimeOffset.UtcNow;
        using var root = rootRequest.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        using var clientKey = RSA.Create(2048);
        using var client = Issue(root, clientKey, now, server: false);
        using var serverKey = RSA.Create(2048);
        var serverCertificate = Issue(root, serverKey, now, server: true);
        WritePrivate(directory, "ca.pem", root.ExportCertificatePem());
        WritePrivate(directory, "client.pem", client.ExportCertificatePem());
        WritePrivate(directory, "client.key", clientKey.ExportPkcs8PrivateKeyPem());
        var clientHash = client.GetCertHashString();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0, endpoint => endpoint.UseHttps(https =>
        {
            https.ServerCertificate = serverCertificate;
            https.ClientCertificateMode = ClientCertificateMode.RequireCertificate;
            https.ClientCertificateValidation = (presented, _, _) => presented.GetCertHashString() == clientHash;
        })));
        var app = builder.Build();
        app.MapPost(HerdFamilyIntentOptions.Route, async (HttpContext http) =>
        {
            Assert.Equal("application/json; charset=utf-8", http.Request.ContentType);
            Assert.False(http.Request.Headers.ContainsKey("Authorization"));
            var request = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted);
            return Results.Json(await respond(request!));
        });
        if (owl is not null)
        {
            foreach (var operation in new[] { "turn", "ack", "context" })
            {
                app.MapPost("/family/v1/owl/" + operation, async (HttpContext http) =>
                {
                    Assert.Equal("application/json; charset=utf-8", http.Request.ContentType);
                    Assert.False(http.Request.Headers.ContainsKey("Authorization"));
                    var request = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted);
                    return Results.Json(await owl(operation, request!));
                });
            }
        }
        var fixture = new HerdFamilyIntentLoopback(app, directory, serverCertificate);
        try { await app.StartAsync(); return fixture; }
        catch { await fixture.DisposeAsync(); throw; }
    }

    public void Register(IServiceCollection services, bool enableOwl = false)
    {
        services.AddLogging();
        services.AddHerdFamilyIntent(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["HerdFamilyIntent:Enabled"] = "true",
            ["HerdFamilyIntent:EnableOwlContext"] = enableOwl ? "true" : "false",
            ["HerdFamilyIntent:Endpoint"] = app.Urls.Single() + HerdFamilyIntentOptions.Route,
            ["HerdFamilyIntent:TrustCertificateFile"] = Path.Combine(directory, "ca.pem"),
            ["HerdFamilyIntent:ClientCertificateFile"] = Path.Combine(directory, "client.pem"),
            ["HerdFamilyIntent:ClientPrivateKeyFile"] = Path.Combine(directory, "client.key"),
        }).Build());
    }

    private static CertificateRequest Request(string name, RSA key) =>
        new("CN=" + name, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

    private static X509Certificate2 Issue(X509Certificate2 root, RSA key, DateTimeOffset now, bool server)
    {
        var request = Request(server ? "Synthetic Herd" : "Synthetic DomusMind", key);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection
            { new(server ? "1.3.6.1.5.5.7.3.1" : "1.3.6.1.5.5.7.3.2") }, true));
        if (server)
        {
            var names = new SubjectAlternativeNameBuilder();
            names.AddIpAddress(IPAddress.Loopback);
            request.CertificateExtensions.Add(names.Build());
        }
        using var certificate = request.Create(root, now.AddHours(-1), now.AddHours(1), Guid.NewGuid().ToByteArray());
        return certificate.CopyWithPrivateKey(key);
    }

    private static void WritePrivate(string directory, string name, string content)
    {
        var path = Path.Combine(directory, name);
        File.WriteAllText(path, content);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }

    public async ValueTask DisposeAsync()
    {
        await app.DisposeAsync();
        server.Dispose();
        Directory.Delete(directory, recursive: true);
    }
}
