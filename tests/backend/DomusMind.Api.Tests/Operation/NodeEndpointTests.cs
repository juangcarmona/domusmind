using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Node.Protocol;
using DomusMind.Node.Tests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

/// <summary>ADR-0019 decision 5: node calls arrive over mutual TLS on their own endpoint, are mapped by certificate fingerprint and are refused before any handler.</summary>
public sealed class NodeEndpointTests
{
    [Fact]
    public async Task Production_origin_boundary_preserves_the_separate_mutual_TLS_node_transport()
    {
        await using var host = await NodeEndpointHost.StartAsync(configureApp: app =>
        {
            app.Configuration["Bff:Origin"] = "https://household.example.invalid";
            app.UseMiddleware<DomusMind.Api.Auth.ProductionOriginBoundary>();
        });
        var (_, token) = await NodeWithToken(host);
        using var certificate = host.Ca.IssueClient("node-a");
        using var client = host.ClientWith(certificate);

        (await client.PostAsync(NodeRoutes.Enrol, Json(EnrolBody(token, "node-a")))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostAsync(NodeRoutes.Claim, Json("{}"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/api/operation/nodes")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var household = host.ClientWith(certificate, host.MainBase);
        household.DefaultRequestHeaders.Host = $"127.0.0.1:{host.NodePort}";
        (await household.PostAsync(NodeRoutes.Claim, Json("{}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await household.GetAsync("/private-origin-proof")).StatusCode.Should().Be(HttpStatusCode.MisdirectedRequest);
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<(Guid NodeId, string Token)> NodeWithToken(NodeEndpointHost host, string name = "node-a")
    {
        await using var scope = host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var time = scope.ServiceProvider.GetRequiredService<TimeProvider>();
        var registered = await new RegisterNode.Handler(db, time).Handle(new RegisterNode.Command(name), CancellationToken.None);
        var token = await new CreateEnrolmentToken.Handler(db, time, Microsoft.Extensions.Options.Options.Create(new OperationOptions()))
            .Handle(new CreateEnrolmentToken.Command(registered.NodeId), CancellationToken.None);
        return (registered.NodeId, token.Token);
    }

    private static string EnrolBody(string token, string name) =>
        JsonSerializer.Serialize(new NodeEnrolment(token, name), NodeProtocolJson.Default.NodeEnrolment);

    [Fact]
    public async Task A_client_without_a_certificate_cannot_connect()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var client = host.ClientWith(null);

        var act = () => client.PostAsync(NodeRoutes.Claim, Json("{}"));

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task A_certificate_from_another_authority_cannot_connect()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var foreign = TestCa.Create("Foreign CA");
        using var certificate = foreign.IssueClient("node-a");
        using var client = host.ClientWith(certificate);

        var act = () => client.PostAsync(NodeRoutes.Claim, Json("{}"));

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task An_expired_certificate_from_the_right_authority_cannot_connect()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var certificate = host.Ca.IssueClient("node-a", TimeSpan.FromDays(-1));
        using var client = host.ClientWith(certificate);

        var act = () => client.PostAsync(NodeRoutes.Claim, Json("{}"));

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task A_chain_valid_certificate_that_is_not_enrolled_is_refused_before_any_handler()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var certificate = host.Ca.IssueClient("node-a");
        using var client = host.ClientWith(certificate);

        var claim = await client.PostAsync(NodeRoutes.Claim, Json("{}"));
        var results = await client.PostAsync(NodeRoutes.Results, Json("{}"));

        claim.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        results.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await using var db = host.NewContext();
        (await db.Requests.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Enrolment_with_a_token_binds_the_certificate_and_the_node_can_then_claim_and_report()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var (nodeId, token) = await NodeWithToken(host);
        using var certificate = host.Ca.IssueClient("node-a");
        using var client = host.ClientWith(certificate);

        (await client.PostAsync(NodeRoutes.Enrol, Json(EnrolBody(token, "node-a")))).StatusCode.Should().Be(HttpStatusCode.OK);

        await using (var db = host.NewContext())
        {
            (await db.Nodes.SingleAsync()).CertificateFingerprint.Should().Be(NodeEndpointHost.Fingerprint(certificate));
            var capability = await db.Capabilities.SingleAsync(c => c.Id == NodeCatalogue.Uptime);
            await new GrantCapability.Handler(db, host.Time).Handle(new GrantCapability.Command(nodeId, NodeCatalogue.Uptime, capability.DefinitionHash, "operator"), CancellationToken.None);
            await new RequestReading.Handler(db, host.Time).Handle(new RequestReading.Command(nodeId, NodeCatalogue.Uptime, [], "operator-agent"), CancellationToken.None);
        }

        var claim = await client.PostAsync(NodeRoutes.Claim, Json("{}"));
        claim.StatusCode.Should().Be(HttpStatusCode.OK);
        var requests = JsonSerializer.Deserialize(await claim.Content.ReadAsStringAsync(), NodeProtocolJson.Default.NodeRequestArray)!;
        var request = requests.Should().ContainSingle().Subject;
        request.CapabilityId.Should().Be("uptime");

        var result = new NodeResult(request.RequestId, request.IdempotencyKey, NodeResultStatus.Succeeded, null,
            new() { ["seconds"] = "120" }, "node:node-a/uptime", DateTimeOffset.UtcNow, new PolicyInfo("1", "ab12"));
        var report = await client.PostAsync(NodeRoutes.Results, Json(JsonSerializer.Serialize(result, NodeProtocolJson.Default.NodeResult)));

        report.StatusCode.Should().Be(HttpStatusCode.OK);
        await using var verify = host.NewContext();
        (await verify.Observations.SingleAsync()).Source.Should().Be("node:node-a/uptime");
    }

    [Fact]
    public async Task A_used_enrolment_token_is_refused_the_second_time_over_the_wire()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var (_, token) = await NodeWithToken(host);
        using var first = host.Ca.IssueClient("node-a");
        using var second = host.Ca.IssueClient("node-a");
        using var firstClient = host.ClientWith(first);
        using var secondClient = host.ClientWith(second);
        (await firstClient.PostAsync(NodeRoutes.Enrol, Json(EnrolBody(token, "node-a")))).StatusCode.Should().Be(HttpStatusCode.OK);

        var again = await secondClient.PostAsync(NodeRoutes.Enrol, Json(EnrolBody(token, "node-a")));

        again.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await using var db = host.NewContext();
        (await db.Nodes.SingleAsync()).CertificateFingerprint.Should().Be(NodeEndpointHost.Fingerprint(first));
    }

    [Fact]
    public async Task An_enrolment_body_with_an_extra_field_is_a_bad_request()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var (_, token) = await NodeWithToken(host);
        using var certificate = host.Ca.IssueClient("node-a");
        using var client = host.ClientWith(certificate);

        var response = await client.PostAsync(NodeRoutes.Enrol, Json($$"""{"token":"{{token}}","nodeName":"node-a","address":"192.0.2.10"}"""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_disabled_node_certificate_is_refused_before_any_handler()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var (nodeId, token) = await NodeWithToken(host);
        using var certificate = host.Ca.IssueClient("node-a");
        using var client = host.ClientWith(certificate);
        await client.PostAsync(NodeRoutes.Enrol, Json(EnrolBody(token, "node-a")));
        await using (var db = host.NewContext())
        {
            await new DisableNode.Handler(db).Handle(new DisableNode.Command(nodeId), CancellationToken.None);
        }

        var claim = await client.PostAsync(NodeRoutes.Claim, Json("{}"));

        claim.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Node_routes_are_not_served_on_the_household_listener()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var plain = host.ClientWith(null, host.MainBase);

        foreach (var route in new[] { NodeRoutes.Enrol, NodeRoutes.Claim, NodeRoutes.Results })
        {
            (await plain.PostAsync(route, Json("{}"))).StatusCode.Should().Be(HttpStatusCode.NotFound, route);
        }
    }

    [Fact]
    public async Task A_spoofed_host_header_does_not_make_the_household_listener_serve_node_routes()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var plain = host.ClientWith(null, host.MainBase);

        foreach (var route in new[] { NodeRoutes.Enrol, NodeRoutes.Claim, NodeRoutes.Results })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = Json("{}") };
            request.Headers.Host = $"anything.example.test:{host.NodePort}";
            (await plain.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.NotFound, route);
        }
    }

    [Fact]
    public async Task Only_node_routes_are_served_on_the_node_listener()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var (_, token) = await NodeWithToken(host);
        using var certificate = host.Ca.IssueClient("node-a");
        using var client = host.ClientWith(certificate);
        await client.PostAsync(NodeRoutes.Enrol, Json(EnrolBody(token, "node-a")));

        (await client.GetAsync("/api/operation/nodes")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.GetAsync("/api/languages")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Home_assignment_requires_the_scoped_home_operator_policy()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var endpoints = host.App.Services.GetServices<EndpointDataSource>().SelectMany(d => d.Endpoints).OfType<RouteEndpoint>();
        var assignment = endpoints.Single(e => e.RoutePattern.RawText!.Contains("/homes/{connectionId:guid}/assignment", StringComparison.Ordinal));
        assignment.Metadata.GetOrderedMetadata<IAuthorizeData>().Should().Contain(a => a.Policy == OperationHomeOperatorPolicy.Name);
    }

    [Fact]
    public async Task Every_operator_endpoint_requires_the_operator_policy_and_no_node_endpoint_does()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        var endpoints = host.App.Services.GetServices<EndpointDataSource>().SelectMany(d => d.Endpoints).OfType<RouteEndpoint>().ToArray();

        var operatorEndpoints = endpoints.Where(e => e.RoutePattern.RawText!.StartsWith("/api/operation", StringComparison.Ordinal)).ToArray();
        var nodeEndpoints = endpoints.Where(e => e.RoutePattern.RawText!.StartsWith("/node/", StringComparison.Ordinal)).ToArray();

        operatorEndpoints.Should().NotBeEmpty("an empty scan would pass vacuously");
        nodeEndpoints.Select(e => e.RoutePattern.RawText).Should().BeEquivalentTo(
            NodeRoutes.Enrol, NodeRoutes.Claim, NodeRoutes.Results,
            NodeExecutionProtocol.AvailabilityPath, NodeExecutionProtocol.ClaimPath, ReportRepositoryAvailability.Path,
            "/node/execution/v1/{id:guid}/heartbeat", "/node/execution/v1/{id:guid}/events",
            "/node/execution/v1/{id:guid}/artifact", "/node/execution/v1/{id:guid}/models",
            "/node/execution/v1/recovery", "/node/execution/v1/recovery/{id:guid}",
            "/node/execution/v1/{id:guid}/stopped", ClaimRepositoryPreparation.Path,
            "/node/preparation/v1/{id:guid}/artifact", "/node/preparation/v1/recovery", "/node/preparation/v1/recovery/{id:guid}",
            ReportApplicationAvailability.Path, ClaimRepositoryApplication.Path, "/node/application/v1/{id:guid}/receipt",
            "/node/application/v1/recovery", "/node/application/v1/recovery/{id:guid}");
        var homeEndpoints = operatorEndpoints.Where(e =>
            e.RoutePattern.RawText!.StartsWith("/api/operation/homes", StringComparison.Ordinal)).ToArray();
        homeEndpoints.Should().NotBeEmpty();
        homeEndpoints.Should().OnlyContain(e => e.Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Any(a => a.Policy == OperationHomeOperatorPolicy.Name));
        operatorEndpoints.Except(homeEndpoints).Should().OnlyContain(e => e.Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Any(a => a.Policy == OperationPolicies.Operator));
        nodeEndpoints.Should().OnlyContain(e => !e.Metadata.GetOrderedMetadata<IAuthorizeData>().Any());
    }

    [Fact]
    public void The_fingerprint_is_the_upper_case_sha256_hex_of_the_certificate()
    {
        using var ca = TestCa.Create("Fingerprint CA");
        using var certificate = ca.IssueClient("node-a");

        NodeTrust.Fingerprint(certificate).Should().Be(certificate.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
    }

    [Fact]
    public void The_trust_anchor_check_accepts_only_certificates_that_chain_to_it()
    {
        using var ca = TestCa.Create("Anchor CA");
        using var other = TestCa.Create("Other CA");
        using var anchor = ca.Certificate;
        using var good = ca.IssueClient("node-a");
        using var foreign = other.IssueClient("node-a");
        using var expired = ca.IssueClient("node-b", TimeSpan.FromDays(-1));

        NodeTrust.ChainsToAnchor(good, anchor).Should().BeTrue();
        NodeTrust.ChainsToAnchor(foreign, anchor).Should().BeFalse();
        NodeTrust.ChainsToAnchor(expired, anchor).Should().BeFalse();
    }
}
