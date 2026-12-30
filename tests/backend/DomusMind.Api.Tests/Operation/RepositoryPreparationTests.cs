using DomusMind.Domain.Operation.Events;
using System.Text.Json;
using DomusMind.Domain.Operation;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Api.Tests.Operation;

public sealed class RepositoryPreparationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 11, 0, 0, TimeSpan.Zero);
    private static RepositoryPreparation Proposal() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        new string('a', 64), new string('b', 64), "{\"question\":\"private preparation question\"}", Now, Now.AddMinutes(5));

    [Fact]
    public void Concrete_confirmation_emits_one_attributable_event_with_no_private_question()
    {
        var p = Proposal();
        p.ConfirmedAt.Should().BeNull();
        p.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<RepositoryPreparationProposed>();
        p.ClearDomainEvents();
        p.Confirm(p.OwnerAccountId, p.NodeId, p.ProfileRevision, p.SourceSha256, p.SpecificationDigest, Now.AddSeconds(1))
            .Should().Be(PreparationConfirmation.Confirmed);
        p.Revision.Should().Be(1);
        p.WorkNotAfter.Should().Be(Now.AddSeconds(61));
        var confirmed = p.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<RepositoryPreparationConfirmed>().Subject;
        confirmed.RootWorkId.Should().Be(p.RootWorkId);
        confirmed.PreparationId.Should().Be(p.Id);
        confirmed.OwnerAccountId.Should().Be(p.OwnerAccountId);
        JsonSerializer.Serialize(confirmed).Should().NotContain("private preparation question").And.NotContain("question");
    }

    [Fact]
    public void Confirmation_and_event_share_the_database_microsecond_precision()
    {
        var p = Proposal();
        p.ClearDomainEvents();
        p.Confirm(p.OwnerAccountId, p.NodeId, p.ProfileRevision, p.SourceSha256, p.SpecificationDigest, Now.AddTicks(7))
            .Should().Be(PreparationConfirmation.Confirmed);
        p.ConfirmedAt.Should().Be(Now);
        p.WorkNotAfter.Should().Be(Now.AddSeconds(60));
        var e = (RepositoryPreparationConfirmed)p.DomainEvents.Single();
        e.WorkNotAfter.Should().Be(p.WorkNotAfter);
        e.OccurredAtUtc.Ticks.Should().Be(p.ConfirmedAt.Value.UtcTicks);
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("node")]
    [InlineData("profile")]
    [InlineData("source")]
    [InlineData("specification")]
    [InlineData("expired")]
    [InlineData("clock-backwards")]
    public void Wrong_owner_changed_inputs_and_expired_previews_cannot_confirm(string change)
    {
        var p = Proposal();
        p.ClearDomainEvents();
        p.Confirm(change == "owner" ? Guid.NewGuid() : p.OwnerAccountId,
            change == "node" ? Guid.NewGuid() : p.NodeId, change == "profile" ? Guid.NewGuid() : p.ProfileRevision,
            change == "source" ? new string('c', 64) : p.SourceSha256,
            change == "specification" ? new string('c', 64) : p.SpecificationDigest,
            change == "expired" ? p.ExpiresAt : change == "clock-backwards" ? Now.AddSeconds(-1) : Now)
            .Should().Be(PreparationConfirmation.Refused);
        p.ConfirmedAt.Should().BeNull();
        p.WorkNotAfter.Should().BeNull();
        p.Revision.Should().Be(0);
        p.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Replay_keeps_the_same_work_identity_and_never_raises_another_start_event()
    {
        var p = Proposal();
        var root = p.RootWorkId;
        p.ClearDomainEvents();
        p.Confirm(p.OwnerAccountId, p.NodeId, p.ProfileRevision, p.SourceSha256, p.SpecificationDigest, Now)
            .Should().Be(PreparationConfirmation.Confirmed);
        p.ClearDomainEvents();
        p.Confirm(p.OwnerAccountId, p.NodeId, p.ProfileRevision, p.SourceSha256, p.SpecificationDigest, Now.AddHours(1))
            .Should().Be(PreparationConfirmation.AlreadyConfirmed);
        p.RootWorkId.Should().Be(root);
        p.Revision.Should().Be(1);
        p.WorkNotAfter.Should().Be(Now.AddSeconds(60));
        p.DomainEvents.Should().BeEmpty();
        p.Confirm(p.OwnerAccountId, p.NodeId, Guid.NewGuid(), p.SourceSha256, p.SpecificationDigest, Now.AddSeconds(1))
            .Should().Be(PreparationConfirmation.Refused);
    }

    [Fact]
    public void Unbounded_or_unidentified_previews_cannot_be_created()
    {
        Action empty = () => new RepositoryPreparation(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('a', 64), new string('b', 64), "private preview", Now, Now.AddMinutes(1));
        Action longLived = () => new RepositoryPreparation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('a', 64), new string('b', 64), "private preview", Now, Now.AddMinutes(11));
        empty.Should().Throw<ArgumentException>();
        longLived.Should().Throw<ArgumentException>();
    }
}
