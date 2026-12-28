using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

/// <summary>Enrolment: a single-use, expiring token binds one certificate fingerprint to one node (ADR-0019 decision 2).</summary>
public sealed class EnrolmentTests
{
    private static async Task<CreateEnrolmentToken.Response> TokenFor(OperationFixture fixture, Guid nodeId) =>
        await new CreateEnrolmentToken.Handler(fixture.Db, fixture.Time, fixture.Options)
            .Handle(new CreateEnrolmentToken.Command(nodeId), CancellationToken.None);

    private static Task EnrolAsync(OperationFixture fixture, string token, string name, string fingerprint) =>
        new Enrol.Handler(fixture.Db, fixture.Time).Handle(new Enrol.Command(token, name, fingerprint), CancellationToken.None);

    private static async Task ShouldRefuse(Func<Task> act, string code) =>
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(code);

    [Fact]
    public async Task The_token_is_stored_only_as_a_hash()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.RegisterAsync();

        var token = await TokenFor(fixture, id);

        token.Token.Length.Should().BeGreaterThanOrEqualTo(32);
        var row = await fixture.Fresh().EnrolmentTokens.SingleAsync();
        row.TokenHash.Should().NotBe(token.Token).And.NotContain(token.Token);
        row.UsedAt.Should().BeNull();
        row.ExpiresAt.Should().Be(fixture.Time.GetUtcNow() + fixture.Options.Value.EnrolmentTokenLifetime);
    }

    [Fact]
    public async Task Enrolling_binds_the_fingerprint_enables_the_node_and_uses_the_token()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.RegisterAsync("node-a");
        var token = await TokenFor(fixture, id);

        await EnrolAsync(fixture, token.Token, "node-a", OperationFixture.FingerprintA);

        using var db = fixture.Fresh();
        var node = await db.Nodes.SingleAsync();
        node.State.Should().Be(NodeState.Enabled);
        node.CertificateFingerprint.Should().Be(OperationFixture.FingerprintA);
        node.EnrolledAt.Should().Be(fixture.Time.GetUtcNow());
        (await db.EnrolmentTokens.SingleAsync()).UsedAt.Should().Be(fixture.Time.GetUtcNow());
    }

    [Fact]
    public async Task A_used_token_is_refused_the_second_time()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.RegisterAsync("node-a");
        var token = await TokenFor(fixture, id);
        await EnrolAsync(fixture, token.Token, "node-a", OperationFixture.FingerprintA);

        await ShouldRefuse(() => EnrolAsync(fixture, token.Token, "node-a", OperationFixture.FingerprintB), OperationCodes.EnrolmentTokenInvalid);

        (await fixture.Fresh().Nodes.SingleAsync()).CertificateFingerprint.Should().Be(OperationFixture.FingerprintA);
    }

    [Fact]
    public async Task An_expired_token_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.RegisterAsync("node-a");
        var token = await TokenFor(fixture, id);
        fixture.Time.Advance(fixture.Options.Value.EnrolmentTokenLifetime + TimeSpan.FromSeconds(1));

        await ShouldRefuse(() => EnrolAsync(fixture, token.Token, "node-a", OperationFixture.FingerprintA), OperationCodes.EnrolmentTokenInvalid);

        (await fixture.Fresh().Nodes.SingleAsync()).State.Should().Be(NodeState.Configured);
    }

    [Fact]
    public async Task An_unknown_token_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await fixture.RegisterAsync("node-a");

        await ShouldRefuse(() => EnrolAsync(fixture, "not-a-real-token", "node-a", OperationFixture.FingerprintA), OperationCodes.EnrolmentTokenInvalid);
    }

    [Fact]
    public async Task A_token_does_not_enrol_a_node_with_a_different_name()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.RegisterAsync("node-a");
        await fixture.RegisterAsync("node-b");
        var token = await TokenFor(fixture, id);

        await ShouldRefuse(() => EnrolAsync(fixture, token.Token, "node-b", OperationFixture.FingerprintA), OperationCodes.EnrolmentTokenInvalid);
    }

    [Fact]
    public async Task A_fingerprint_bound_to_another_node_is_refused()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await fixture.EnrolledAsync("node-a", OperationFixture.FingerprintA);
        var other = await fixture.RegisterAsync("node-b");
        var token = await TokenFor(fixture, other);

        await ShouldRefuse(() => EnrolAsync(fixture, token.Token, "node-b", OperationFixture.FingerprintA), OperationCodes.CertificateBoundToAnotherNode);
    }

    [Fact]
    public async Task A_disabled_node_cannot_enrol()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.RegisterAsync("node-a");
        var token = await TokenFor(fixture, id);
        await new DisableNode.Handler(fixture.Db).Handle(new DisableNode.Command(id), CancellationToken.None);

        await ShouldRefuse(() => EnrolAsync(fixture, token.Token, "node-a", OperationFixture.FingerprintA), OperationCodes.NodeDisabled);
    }

    [Fact]
    public async Task A_second_token_binds_a_renewed_certificate_to_the_same_node()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var id = await fixture.EnrolledAsync("node-a", OperationFixture.FingerprintA);
        var token = await TokenFor(fixture, id);

        await EnrolAsync(fixture, token.Token, "node-a", OperationFixture.FingerprintB);

        (await fixture.Fresh().Nodes.SingleAsync()).CertificateFingerprint.Should().Be(OperationFixture.FingerprintB);
    }
}
