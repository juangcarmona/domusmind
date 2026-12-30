using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Infrastructure.Messaging;
using System.Security.Claims;
using System.Text.Encodings.Web;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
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

    private IOperatorAgentGate? gate;
    private IAgentAuthority? authority;
    private string? postgres;
    private Action<IServiceCollection>? configure;
    private TimeProvider? clock;
    private Action<WebApplication>? configureApp;

    /// <summary>
    /// Starts the host. <paramref name="gate"/> replaces the default-deny agent gate; <paramref name="postgresConnectionString"/>
    /// swaps the in-memory store for a migrated PostgreSQL database.
    /// </summary>
    public static async Task<NodeEndpointHost> StartAsync(IOperatorAgentGate? gate = null, string? postgresConnectionString = null, IAgentAuthority? authority = null, Action<IServiceCollection>? configure = null, TimeProvider? clock = null,
        Action<WebApplication>? configureApp = null)
    {
        var host = new NodeEndpointHost { gate = gate, postgres = postgresConnectionString, authority = authority, configure = configure, clock = clock, configureApp = configureApp };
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
        builder.Services.AddSingleton<TimeProvider>(clock ?? Time);
        builder.Services.AddDbContext<OperationDbContext>(o =>
        {
            if (postgres is null)
            {
                o.UseInMemoryDatabase(store);
            }
            else
            {
                OperationPersistence.Configure(o, postgres);
            }
        });
        if (gate is not null)
        {
            builder.Services.AddSingleton(gate);
        }

        // The agent group requires the work token policy. The test scheme stands for the agents host token: the header names item and generation.
        builder.Services.AddAuthentication(WorkScheme).AddScheme<AuthenticationSchemeOptions, WorkHeaderHandler>(WorkScheme, _ => { });
        builder.Services.AddAuthorizationBuilder().AddPolicy(AgentWorkAccess.Policy, p => p
            .AddAuthenticationSchemes(WorkScheme).RequireAuthenticatedUser());
        builder.Services.AddSingleton(authority ?? new RefusingAuthority());
        builder.Services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        builder.Services.AddScoped<IQueryDispatcher, QueryDispatcher>();
        builder.Services.AddSingleton<DomusMind.Application.Abstractions.Security.ICurrentUser, NoSignedInUser>();
        builder.Services.AddSingleton<IWorkLeases, LiveLeases>();
        builder.Services.AddSingleton<IHouseholdProposalAdmission, TestHouseholdProposalAdmission>();
        configure?.Invoke(builder.Services);
        builder.Services.AddOperationModule(builder.Configuration);
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.ConfigureOperationNodeEndpoint(OperationOptions.From(builder.Configuration));
            kestrel.Listen(IPAddress.Loopback, MainPort);
        });
        App = builder.Build();
        App.UseAuthentication();
        App.UseAuthorization();
        configureApp?.Invoke(App);
        App.MapOperationEndpoints();
        await using (var scope = App.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
            if (postgres is not null)
            {
                await db.Database.MigrateAsync();
            }

            await CapabilitySeeder.SeedAsync(db, CancellationToken.None);
        }

        await App.StartAsync();
    }

    public const string WorkScheme = "TestWork";
    public const string WorkHeader = "X-Test-Work";

    /// <summary>The work item and generation the test token names.</summary>
    public static readonly WorkTokenSubject Subject = new(Guid.Parse("00000000-0000-0000-0000-0000000000a1"), 1);

    /// <summary>A client of the household endpoint that carries a valid work token (the agents host).</summary>
    public HttpClient WorkClient()
    {
        var client = new HttpClient { BaseAddress = MainBase };
        client.DefaultRequestHeaders.Add(WorkHeader, $"{Subject.ItemId}:{Subject.Generation}");
        return client;
    }

    /// <summary>The household routes need a current user to be mapped. No test of this host signs anybody in.</summary>
    private sealed class NoSignedInUser : DomusMind.Application.Abstractions.Security.ICurrentUser
    {
        public Guid? UserId => null;
        public string? Email => null;
        public bool IsAuthenticated => false;
        public IReadOnlyCollection<string> Roles => [];
    }

    private sealed class LiveLeases : IWorkLeases
    {
        public Task<bool> IsCurrentAsync(Guid itemId, int generation, CancellationToken cancellationToken) => Task.FromResult(true);
    }

    private sealed class RefusingAuthority : IAgentAuthority
    {
        public Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken cancellationToken) =>
            Task.FromResult(AgentDerivation.Refused(AgentRefusal.Forbidden));
    }

    private sealed class WorkHeaderHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(WorkHeader, out var value) || value.ToString().Split(':') is not [var item, var generation])
                return Task.FromResult(AuthenticateResult.NoResult());

            var identity = new ClaimsIdentity(
                [new Claim(AgentWorkAccess.ItemClaim, item), new Claim(AgentWorkAccess.GenerationClaim, generation)], WorkScheme);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), WorkScheme)));
        }
    }

    public OperationDbContext NewContext() => postgres is null
        ? new(new DbContextOptionsBuilder<OperationDbContext>().UseInMemoryDatabase(store).Options)
        : new(OperationPersistence.Options(postgres));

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
