using System.Net.Security;
using System.Text.Json;
using DomusMind.Node.Identity;
using DomusMind.Node.Polling;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Identity;

[Collection("node-core")]
public sealed class MutualTlsTests : IAsyncLifetime
{
    private readonly TestCa _ca = TestCa.Create("Test Operator CA");
    private TestCore _core = null!;
    private System.Security.Cryptography.X509Certificates.X509Certificate2 _client = null!;

    public async Task InitializeAsync()
    {
        _client = _ca.IssueClient("node-a");
        _core = await TestCore.StartAsync(_ca, _ca.IssueServer());
        _core.BoundFingerprints.Add(_client.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
    }

    public async Task DisposeAsync()
    {
        await _core.DisposeAsync();
        _ca.Dispose();
    }

    [Fact]
    public async Task The_node_presents_its_certificate_and_the_core_maps_it()
    {
        using var files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
        var client = new CoreClient(files.CreateClient());

        var batch = await client.ClaimAsync(CancellationToken.None);

        batch.Should().BeEmpty();
        _core.ClientFingerprints.Should().ContainSingle().Which.Should()
            .Be(_client.GetCertHashString(System.Security.Cryptography.HashAlgorithmName.SHA256));
    }

    [Fact]
    public async Task A_connection_without_a_client_certificate_is_refused()
    {
        using var files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
        var anchor = _ca.Certificate;
        using var handler = new SocketsHttpHandler();
        handler.SslOptions.RemoteCertificateValidationCallback = (_, certificate, chain, errors) =>
            AnchorValidator.Validate(certificate is null ? null : new(certificate), chain, errors, anchor);
        using var http = new HttpClient(handler) { BaseAddress = new Uri(files.Config.CoreUrl) };

        var act = () => new CoreClient(http).ClaimAsync(CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
        _core.ClientFingerprints.Should().BeEmpty("the handshake failed before any request");
    }

    [Fact]
    public async Task A_server_that_does_not_chain_to_the_configured_anchor_is_refused()
    {
        using var other = TestCa.Create("Some Other CA");
        using var files = new NodeFiles(other.Certificate, _client, _core.BaseAddress);
        var client = new CoreClient(files.CreateClient());

        var act = () => client.ClaimAsync(CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
        _core.ClaimCount.Should().Be(0);
    }

    [Fact]
    public async Task A_client_certificate_from_an_unknown_authority_is_refused()
    {
        using var other = TestCa.Create("Some Other CA");
        using var stranger = other.IssueClient("node-a");
        using var files = new NodeFiles(_ca.Certificate, stranger, _core.BaseAddress);
        var client = new CoreClient(files.CreateClient());

        var act = () => client.ClaimAsync(CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();
        _core.ClaimCount.Should().Be(0);
    }

    [Fact]
    public async Task A_valid_certificate_that_is_not_bound_to_a_node_cannot_claim_but_can_enrol()
    {
        using var unbound = _ca.IssueClient("node-b");
        using var files = new NodeFiles(_ca.Certificate, unbound, _core.BaseAddress);
        var client = new CoreClient(files.CreateClient());

        var claim = () => client.ClaimAsync(CancellationToken.None);
        await claim.Should().ThrowAsync<HttpRequestException>();
        await client.EnrolAsync("one-time-token", "node-b", CancellationToken.None);

        _core.ClaimCount.Should().Be(0);
        _core.EnrolmentBodies.Should().HaveCount(1);
    }

    [Fact]
    public async Task Enrolment_sends_only_the_token_and_the_node_name()
    {
        using var files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
        var client = new CoreClient(files.CreateClient());

        await client.EnrolAsync("one-time-token", "node-a", CancellationToken.None);

        var body = _core.EnrolmentBodies.Should().ContainSingle().Subject;
        using var json = JsonDocument.Parse(body);
        json.RootElement.EnumerateObject().Select(p => p.Name).Order().Should().Equal("nodeName", "token");
        json.RootElement.GetProperty("token").GetString().Should().Be("one-time-token");
        json.RootElement.GetProperty("nodeName").GetString().Should().Be("node-a");
    }

    [Fact]
    public void The_certificate_expiry_is_counted_in_days_from_the_clock()
    {
        using var short30 = _ca.IssueClient("node-c", TimeSpan.FromDays(30));
        using var files = new NodeFiles(_ca.Certificate, short30, _core.BaseAddress);
        using var identity = NodeIdentity.Load(files.Config);

        var days = identity.ExpiryDays(TimeProvider.System);

        days.Should().BeInRange(29.5, 30.01);
    }

    [Fact]
    public void An_unreadable_certificate_file_fails_to_load()
    {
        using var files = new NodeFiles(_ca.Certificate, _client, _core.BaseAddress);
        File.WriteAllText(files.Config.CertificatePath, "not a certificate");

        var act = () => NodeIdentity.Load(files.Config);

        act.Should().Throw<System.Security.Cryptography.CryptographicException>();
    }
}
