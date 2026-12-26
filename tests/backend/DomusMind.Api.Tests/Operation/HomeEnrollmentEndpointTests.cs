using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Operation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

public sealed class HomeEnrollmentEndpointTests
{
    private const string Route = "/api/operation/homes";
    private const string ProbeEntity = "sensor.study_temperature";
    private const string Origin = "https://private-home.example.test";
    private const string Token = "synthetic-token";

    [Fact]
    public async Task Private_mapping_review_enable_and_real_verification_are_independent()
    {
        var connectionId = Guid.NewGuid();
        var tokenFile = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(tokenFile, Token);
            var transport = new ProbeTransport();
            await using var host = await NodeEndpointHost.StartAsync(configure: services =>
            {
                services.AddSingleton<IClaimsTransformation, TestOperator>();
                services.AddSingleton<IHttpClientFactory>(transport);
                services.Configure<HomeAssistantReadOptions>(options => options.Connections[connectionId.ToString("D")] =
                    new HomeAssistantReadConnection { Endpoint = Origin, TokenFile = tokenFile });
            });
            using var client = host.WorkClient();
            var homeRoute = Route + "/" + connectionId.ToString("D");

            var unconfigured = await client.PostAsJsonAsync(Route, new { connectionId = Guid.NewGuid(), homeId = Guid.NewGuid(), name = "Unknown home" });
            unconfigured.StatusCode.Should().Be(HttpStatusCode.Conflict);

            var registered = await client.PostAsJsonAsync(Route, new { connectionId, homeId = Guid.NewGuid(), name = "Study" });
            registered.StatusCode.Should().Be(HttpStatusCode.Created);
            transport.Reads.Should().Be(0);
            var home = await ReadHomeAsync(client);
            home.GetProperty("configured").GetBoolean().Should().BeTrue();
            home.GetProperty("enabled").GetBoolean().Should().BeFalse();
            var read = home.GetProperty("readState");
            read.GetProperty("authorized").GetBoolean().Should().BeFalse();
            read.GetProperty("verified").GetBoolean().Should().BeFalse();

            var beforeReview = await client.PostAsJsonAsync(homeRoute + "/read-state/verify",
                new { entityId = ProbeEntity, expectedRevision = Revision(home) });
            beforeReview.StatusCode.Should().Be(HttpStatusCode.Conflict);
            transport.Reads.Should().Be(0);
            var wrongRevision = await client.PutAsJsonAsync(homeRoute + "/read-state/review",
                new { observedDefinitionHash = "outdated", expectedRevision = Revision(home) });
            wrongRevision.StatusCode.Should().Be(HttpStatusCode.Conflict);

            var review = await client.PutAsJsonAsync(homeRoute + "/read-state/review",
                new { observedDefinitionHash = read.GetProperty("observedDefinitionHash").GetString(), expectedRevision = Revision(home) });
            review.StatusCode.Should().Be(HttpStatusCode.NoContent);
            home = await ReadHomeAsync(client);
            home.GetProperty("readState").GetProperty("authorized").GetBoolean().Should().BeTrue();
            home.GetProperty("readState").GetProperty("verified").GetBoolean().Should().BeFalse();
            var probe = await client.PostAsJsonAsync(homeRoute + "/read-state/verify",
                new { entityId = ProbeEntity, expectedRevision = Revision(home) });
            probe.StatusCode.Should().Be(HttpStatusCode.OK);
            (await probe.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("verified").GetBoolean().Should().BeTrue();
            transport.Reads.Should().Be(1);

            home = await ReadHomeAsync(client);
            home.GetProperty("enabled").GetBoolean().Should().BeFalse();
            home.GetProperty("readState").GetProperty("verified").GetBoolean().Should().BeTrue();
            var enable = await client.PutAsJsonAsync(homeRoute + "/enabled", new { enabled = true, expectedRevision = Revision(home) });
            enable.StatusCode.Should().Be(HttpStatusCode.NoContent);
            home = await ReadHomeAsync(client);
            home.GetProperty("enabled").GetBoolean().Should().BeTrue();

            transport.Status = HttpStatusCode.Unauthorized;
            var failed = await client.PostAsJsonAsync(homeRoute + "/read-state/verify",
                new { entityId = ProbeEntity, expectedRevision = Revision(home) });
            (await failed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("verified").GetBoolean().Should().BeFalse();
            home = await ReadHomeAsync(client);
            home.GetProperty("readState").GetProperty("authorized").GetBoolean().Should().BeTrue();
            home.GetProperty("readState").GetProperty("verified").GetBoolean().Should().BeFalse();
            await using var db = host.NewContext();
            var stored = await db.HomeAssistantConnections.Include(x => x.Entities).SingleAsync();
            stored.Entities.Should().ContainSingle(x => x.EntityId == ProbeEntity && !x.Classified);
        }
        finally
        {
            File.Delete(tokenFile);
        }
    }

    [Fact]
    public async Task A_signed_in_caller_without_operator_authority_cannot_enroll()
    {
        await using var host = await NodeEndpointHost.StartAsync();
        using var client = host.WorkClient();
        var result = await client.PostAsJsonAsync(Route, new { connectionId = Guid.NewGuid(), homeId = Guid.NewGuid(), name = "Study" });
        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetAsync(Route)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Configured_local_operator_can_list_and_assign_home_connections_without_gaining_access_to_nodes()
    {
        var localOperator = Guid.NewGuid();
        await using var host = await NodeEndpointHost.StartAsync(configure: services =>
        {
            services.Configure<OperationHomeOperatorOptions>(options => options.UserIds.Add(localOperator));
            services.AddSingleton<IClaimsTransformation>(new TestLocalOperator(localOperator));
        });
        using var client = host.WorkClient();

        var home = DomusMind.Modules.Operation.Domain.HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Configured");
        home.SetConfigured(true);
        await using var db = host.NewContext();
        db.HomeAssistantConnections.Add(home);
        await db.SaveChangesAsync();

        (await client.GetAsync(Route)).StatusCode.Should().Be(HttpStatusCode.OK);
        var assignment = await client.PutAsJsonAsync($"/api/operation/homes/{home.Id:D}/assignment", new { familyId = FakeMembers.FamilyId });
        assignment.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await db.Entry(home).ReloadAsync();
        home.AssignedFamilyId.Should().Be(FakeMembers.FamilyId);
        (await client.GetAsync("/api/operation/nodes")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static long Revision(JsonElement home) => home.GetProperty("revision").GetInt64();

    private static async Task<JsonElement> ReadHomeAsync(HttpClient client)
    {
        var json = await client.GetStringAsync(Route);
        json.Should().NotContain(Origin).And.NotContain(Token);
        return JsonSerializer.Deserialize<JsonElement>(json)[0];
    }

    private sealed class TestOperator : IClaimsTransformation
    {
        public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            if (principal.Identity is ClaimsIdentity { IsAuthenticated: true } identity && !principal.IsInRole(OperationPolicies.OperatorRole))
                identity.AddClaim(new Claim(identity.RoleClaimType, OperationPolicies.OperatorRole));
            return Task.FromResult(principal);
        }
    }

    private sealed class TestLocalOperator(Guid id) : IClaimsTransformation
    {
        public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            if (principal.Identity is ClaimsIdentity { IsAuthenticated: true } identity && !principal.HasClaim(x => x.Type == ClaimTypes.NameIdentifier))
                identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, id.ToString("D")));
            return Task.FromResult(principal);
        }
    }

    private sealed class ProbeTransport : HttpMessageHandler, IHttpClientFactory
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public int Reads { get; private set; }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Reads++;
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsoluteUri.Should().Be(Origin + "/api/states/" + ProbeEntity);
            request.Headers.Authorization!.Parameter.Should().Be(Token);
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(
                    """{"entity_id":"sensor.study_temperature","state":"19","last_updated":"2026-01-01T00:00:00Z"}""",
                    Encoding.UTF8, "application/json"),
            });
        }
    }
}
