using System.Net;
using System.Security.Cryptography.X509Certificates;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Https;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>
/// The mutual TLS listener for nodes (ADR-0019 decision 5). It requires a client certificate that chains to the configured trust
/// anchor. The household listener never asks for one. Which node a certificate belongs to is decided in
/// <see cref="NodeBoundaryMiddleware"/>, before any handler.
/// </summary>
internal static class NodeEndpoint
{
    public static void ConfigureOperationNodeEndpoint(this KestrelServerOptions kestrel, OperationOptions options)
    {
        var endpoint = options.NodeEndpoint;
        if (!endpoint.Enabled)
        {
            return;
        }

        var server = LoadServerCertificate(endpoint);
        var anchor = LoadAnchor(endpoint);
        kestrel.Listen(IPAddress.Parse(endpoint.Address), endpoint.Port, listen =>
            listen.UseHttps(https =>
            {
                https.ServerCertificate = server;
                https.ClientCertificateMode = ClientCertificateMode.RequireCertificate;
                https.ClientCertificateValidation = (certificate, _, _) => NodeTrust.ChainsToAnchor(certificate, anchor);
            }));
    }

    private static X509Certificate2 LoadServerCertificate(NodeEndpointOptions endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint.ServerCertificatePath) || string.IsNullOrWhiteSpace(endpoint.ServerCertificateKeyPath))
        {
            throw new InvalidOperationException("Operation:NodeEndpoint needs ServerCertificatePath and ServerCertificateKeyPath when the port is set.");
        }

        using var pem = X509Certificate2.CreateFromPemFile(endpoint.ServerCertificatePath, endpoint.ServerCertificateKeyPath);
        return X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pfx), null);
    }

    private static X509Certificate2 LoadAnchor(NodeEndpointOptions endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint.TrustAnchorPath))
        {
            throw new InvalidOperationException("Operation:NodeEndpoint needs TrustAnchorPath when the port is set.");
        }

        return X509CertificateLoader.LoadCertificateFromFile(endpoint.TrustAnchorPath);
    }
}

/// <summary>Puts <see cref="NodeBoundaryMiddleware"/> in front of the whole pipeline without a line in Program.cs.</summary>
internal sealed class NodeBoundaryStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.UseMiddleware<NodeBoundaryMiddleware>();
        next(app);
    };
}

/// <summary>
/// On the node listener only the node routes exist, and every node route except enrolment needs a certificate bound to an
/// enabled node: an unknown, disabled or unbound certificate is refused here, before any handler. Enrolment accepts an
/// unbound, chain-valid certificate because the token is what proves the operator's intent.
/// </summary>
internal sealed class NodeBoundaryMiddleware(RequestDelegate next, IOptions<OperationOptions> options)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var port = options.Value.NodeEndpoint.Port;
        if (port == 0)
        {
            await next(context);
            return;
        }

        if (context.Connection.LocalPort != port)
        {
            // The route host filter matches the client-supplied Host header, so this check, on the real local port, is the boundary.
            if (context.Request.Path.StartsWithSegments("/node"))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next(context);
            return;
        }

        if (!context.Request.Path.StartsWithSegments("/node"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var certificate = context.Connection.ClientCertificate;
        if (certificate is null)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var fingerprint = NodeTrust.Fingerprint(certificate);
        context.Items[OperationHttp.FingerprintItem] = fingerprint;
        if (context.Request.Path == NodeRoutes.Enrol)
        {
            await next(context);
            return;
        }

        var db = context.RequestServices.GetRequiredService<OperationDbContext>();
        var node = await db.Nodes.AsNoTracking()
            .Where(n => n.CertificateFingerprint == fingerprint)
            .Select(n => new { n.Id, n.State })
            .SingleOrDefaultAsync(context.RequestAborted);
        if (node is null || node.State != Domain.NodeState.Enabled)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        context.Items[OperationHttp.NodeIdItem] = node.Id;
        await next(context);
    }
}
