using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.Events;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;
using FluentAssertions;

namespace DomusMind.Domain.Tests.Chats;

/// <summary>TERM-NOTICES-THREAD: one private thread per member, written to by an agent, answering no member message.</summary>
public sealed class NoticesThreadTests
{
    [Fact]
    public void A_notices_thread_has_exactly_one_participant_its_member()
    {
        var member = Guid.NewGuid();

        var thread = ChatThread.CreateNotices(ChatThreadId.New(), FamilyId.New(), member, DateTime.UtcNow);

        thread.Kind.Should().Be("Notices");
        thread.CreatedByMemberId.Should().Be(member);
        thread.Participants.Select(x => x.MemberId).Should().ContainSingle().Which.Should().Be(member);
        thread.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ChatThreadCreated>();
    }

    [Fact]
    public void A_notice_names_its_agent()
    {
        var thread = ChatThreadId.New();

        var message = ChatMessage.PostNotice(ChatMessageId.New(), thread.Value, FamilyId.New(), " Owl ", "  The dentist moved to Monday.  ", DateTime.UtcNow);

        message.AgentName.Should().Be("Owl");
        message.Text.Should().Be("The dentist moved to Monday.");
        message.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ChatMessagePosted>();
    }

    [Theory]
    [InlineData("", "text")]
    [InlineData("Owl", "  ")]
    public void A_notice_needs_an_agent_name_and_text(string agent, string text)
    {
        var act = () => ChatMessage.PostNotice(ChatMessageId.New(), Guid.NewGuid(), FamilyId.New(), agent, text, DateTime.UtcNow);

        act.Should().Throw<ArgumentException>();
    }
}
