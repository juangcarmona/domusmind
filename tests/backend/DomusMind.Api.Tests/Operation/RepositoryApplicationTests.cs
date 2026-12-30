using System.Text.Json;
using DomusMind.Domain.Operation;
using DomusMind.Domain.Operation.Events;

namespace DomusMind.Api.Tests.Operation;

public sealed class RepositoryApplicationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 14, 0, 0, TimeSpan.Zero);
    private static RepositoryApplication Proposal() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), new string('a', 64), new string('b', 64), "private before and after", Now, Now.AddMinutes(5));

    [Fact]
    public void Only_one_confirmation_event_can_enqueue_the_exact_work_and_it_contains_no_file_content()
    {
        var application = Proposal();
        application.ClearDomainEvents();
        application.Confirm(application.OwnerAccountId, application.NodeId, application.ProfileRevision, application.SpecificationDigest, Now.AddTicks(7))
            .Should().Be(ApplicationConfirmation.Confirmed);
        application.WorkNotAfter.Should().Be(Now.AddSeconds(30));
        var e = application.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<RepositoryApplicationConfirmed>().Subject;
        e.OccurredAtUtc.Ticks.Should().Be(application.ConfirmedAt!.Value.UtcTicks);
        JsonSerializer.Serialize(e).Should().NotContain("private before and after");
        application.ClearDomainEvents();
        application.Confirm(application.OwnerAccountId, application.NodeId, application.ProfileRevision, application.SpecificationDigest, Now.AddHours(1))
            .Should().Be(ApplicationConfirmation.AlreadyConfirmed);
        application.WorkNotAfter.Should().Be(Now.AddSeconds(30));
        application.DomainEvents.Should().BeEmpty();
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("node")]
    [InlineData("revision")]
    [InlineData("digest")]
    [InlineData("expired")]
    public void A_different_owner_scope_or_expired_preview_cannot_confirm(string change)
    {
        var application = Proposal();
        application.ClearDomainEvents();
        application.Confirm(change == "owner" ? Guid.NewGuid() : application.OwnerAccountId,
            change == "node" ? Guid.NewGuid() : application.NodeId, change == "revision" ? Guid.NewGuid() : application.ProfileRevision,
            change == "digest" ? new string('f', 64) : application.SpecificationDigest, change == "expired" ? application.ExpiresAt : Now)
            .Should().Be(ApplicationConfirmation.Refused);
        application.DomainEvents.Should().BeEmpty(); application.ConfirmedAt.Should().BeNull();
    }

    [Fact]
    public void A_late_unknown_receipt_is_retained_once_without_rewriting_the_preparation_or_claiming_success()
    {
        var application = Proposal();
        var execution = Guid.NewGuid();
        application.Observe(execution, new string('c', 64), "unknown", Now).Should().BeFalse();
        application.Confirm(application.OwnerAccountId, application.NodeId, application.ProfileRevision, application.SpecificationDigest, Now);
        application.ClearDomainEvents();
        application.Observe(execution, new string('c', 64), "unknown", Now.AddHours(1)).Should().BeTrue();
        application.Observe(execution, new string('c', 64), "unknown", Now.AddHours(2)).Should().BeTrue();
        application.Observe(execution, new string('d', 64), "applied", Now.AddHours(2)).Should().BeFalse();
        application.ReceiptJson.Should().Be("unknown"); application.ReceiptExecutionId.Should().Be(execution);
        application.DomainEvents.Should().ContainSingle();
    }
}
