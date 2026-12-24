using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;

namespace DomusMind.Node.Tests.Support;

/// <summary>
/// An in-process stand-in for the core's node endpoint: Kestrel with a required client certificate chained to the test CA.
/// Only certificates whose fingerprint is bound may claim and report; enrolment takes any chain-valid certificate.
/// </summary>
internal sealed class TestCore : IAsyncDisposable
{
    private readonly WebApplication _app;

    public ConcurrentQueue<NodeRequest> Pending { get; } = new();
    public ConcurrentBag<string> EnrolmentBodies { get; } = [];
    public ConcurrentBag<NodeResult> Reported { get; } = [];
    public ConcurrentBag<string> ClientFingerprints { get; } = [];
    public HashSet<string> BoundFingerprints { get; } = [];
    public int ClaimCount;
    public string BaseAddress { get; }
    public int Port { get; }

    private TestCore(WebApplication app, string baseAddress, int port)
    {
        _app = app;
        BaseAddress = baseAddress;
        Port = port;
    }

    public static async Task<TestCore> StartAsync(TestCa ca, X509Certificate2 serverCertificate, int port = 0)
    {
        TestCore? core = null;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, port, listen =>
            listen.UseHttps(https =>
            {
                https.ServerCertificate = serverCertificate;
                https.ClientCertificateMode = ClientCertificateMode.RequireCertificate;
                https.ClientCertificateValidation = (certificate, _, _) => ChainsTo(ca, certificate);
            })));
        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            var fingerprint = context.Connection.ClientCertificate?.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256) ?? string.Empty;
            core!.ClientFingerprints.Add(fingerprint);
            var enrol = context.Request.Path == NodeRoutes.Enrol;
            if (fingerprint.Length == 0 || (!enrol && !core.BoundFingerprints.Contains(fingerprint)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await next();
        });
        app.MapPost(NodeRoutes.Enrol, async (HttpContext context) =>
        {
            using var reader = new StreamReader(context.Request.Body);
            core!.EnrolmentBodies.Add(await reader.ReadToEndAsync());
            return Results.Ok();
        });
        app.MapPost(NodeRoutes.Claim, (HttpContext context) =>
        {
            Interlocked.Increment(ref core!.ClaimCount);
            var batch = new List<NodeRequest>();
            while (core.Pending.TryDequeue(out var request))
            {
                batch.Add(request);
            }

            return Results.Text(JsonSerializer.Serialize(batch.ToArray(), NodeProtocolJson.Default.NodeRequestArray), "application/json");
        });
        app.MapPost(NodeRoutes.Results, async (HttpContext context) =>
        {
            var result = await JsonSerializer.DeserializeAsync(context.Request.Body, NodeProtocolJson.Default.NodeResult);
            core!.Reported.Add(result!);
            return Results.Ok();
        });
        await app.StartAsync();
        var address = app.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>()
            .Features.Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()!.Addresses.First();
        var uri = new Uri(address);
        core = new TestCore(app, $"https://127.0.0.1:{uri.Port}", uri.Port);
        return core;
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }

    private static bool ChainsTo(TestCa ca, X509Certificate2 certificate)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(ca.Certificate);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return chain.Build(certificate);
    }
}
