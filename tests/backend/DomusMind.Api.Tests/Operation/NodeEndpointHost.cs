using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// The real Operation module on two loopback listeners: the mutual TLS node endpoint (client certificate required,
/// chained to a runtime-generated test CA) and a plain listener standing for the household endpoint. The store is in memory.
/// </summary>
internal sealed class NodeEndpointHost : IAsyncDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "operation-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string store = "operation-" + Guid.NewGuid().ToString("N");

    public TestCa Ca { get; } = TestCa.Create("Test Operation CA");
    public WebApplication App { get; private set; } = null!;
    public FakeTime Time { get; } = new(DateTimeOffset.UtcNow);
    public int NodePort { get; private set; }
    public int MainPort { get; private set; }
    public Uri NodeBase => new($"https://127.0.0.1:{NodePort}");
    public Uri MainBase => new($"http://127.0.0.1:{MainPort}");

    public static async Task<NodeEndpointHost> StartAsync()
    {
        var host = new NodeEndpointHost();
        await host.StartCoreAsync();
        return host;
    }

    private async Task StartCoreAsync()
    {
        Directory.CreateDirectory(directory);
        NodePort = FreePort();
        MainPort = FreePort();
        using var server = Ca.IssueServer();
        PemFiles.WriteCertificate(Path.Combine(directory, "server.pem"), server);
        PemFiles.WriteKey(Path.Combine(directory, "server.key"), server);
        File.WriteAllText(Path.Combine(directory, "anchor.pem"), Ca.Certificate.ExportCertificatePem());

        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Operation:NodeEndpoint:Port"] = NodePort.ToString(),
            ["Operation:NodeEndpoint:Address"] = "127.0.0.1",
            ["Operation:NodeEndpoint:ServerCertificatePath"] = Path.Combine(directory, "server.pem"),
            ["Operation:NodeEndpoint:ServerCertificateKeyPath"] = Path.Combine(directory, "server.key"),
            ["Operation:NodeEndpoint:TrustAnchorPath"] = Path.Combine(directory, "anchor.pem"),
        });
        builder.Services.AddSingleton<TimeProvider>(Time);
        builder.Services.AddDbContext<OperationDbContext>(o => o.UseInMemoryDatabase(store));
        builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        builder.Services.AddOperationModule(builder.Configuration);
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.ConfigureOperationNodeEndpoint(OperationOptions.From(builder.Configuration));
            kestrel.Listen(IPAddress.Loopback, MainPort);
        });
        App = builder.Build();
        App.MapOperationEndpoints();
        await using (var scope = App.Services.CreateAsyncScope())
        {
            await CapabilitySeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<OperationDbContext>(), CancellationToken.None);
        }

        await App.StartAsync();
    }

    public OperationDbContext NewContext() =>
        new(new DbContextOptionsBuilder<OperationDbContext>().UseInMemoryDatabase(store).Options);

    /// <summary>A client that presents the given certificate (or none) and trusts the test CA for the server.</summary>
    public HttpClient ClientWith(X509Certificate2? certificate, Uri? baseAddress = null)
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
            SslProtocols = System.Security.Authentication.SslProtocols.Tls13 | System.Security.Authentication.SslProtocols.Tls12
        };
        if (certificate is not null)
        {
            handler.ClientCertificates.Add(certificate);
        }

        return new HttpClient(handler) { BaseAddress = baseAddress ?? NodeBase };
    }

    public static string Fingerprint(X509Certificate2 certificate) => NodeTrust.Fingerprint(certificate);

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    public async ValueTask DisposeAsync()
    {
        await App.StopAsync();
        await App.DisposeAsync();
        Ca.Dispose();
        try { Directory.Delete(directory, recursive: true); } catch (IOException) { }
    }
}
