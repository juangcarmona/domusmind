using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Abstractions;
using DomusMind.Modules.Chats;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Chats;

/// <summary>A published work result goes into the Notices thread of one member, once per delivery key (TERM-NOTICES-THREAD).</summary>
public sealed class ChatPublicationsTests
{
    private readonly Guid household = Guid.NewGuid();
    private readonly HouseholdMember alex = new(Guid.NewGuid(), "Alex", "Alex", Guid.NewGuid(), "Adult", true);
    private readonly HouseholdMember sam = new(Guid.NewGuid(), "Sam", "Sam", Guid.NewGuid(), "Adult", true);
    private readonly HouseholdMember child = new(Guid.NewGuid(), "Robin", "Robin", null, "Child", false);

    private (ChatPublications Service, ChatsDbContext Db) Create()
    {
        var db = new ChatsDbContext(new DbContextOptionsBuilder<ChatsDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        return (new ChatPublications(db, new SavingWriter(db), new Roster(household, alex, sam, child)), db);
    }

    private AgentNotice Notice(HouseholdMember to, string key = "k1", string text = "The dentist moved to Monday.") =>
        new(household, to.AuthUserId!.Value, "Owl", key, text);

    [Fact]
    public async Task A_notice_creates_the_notices_thread_of_the_recipient_and_writes_the_message_there()
    {
        var (service, db) = Create();

        var outcome = await service.PublishNoticeAsync(Notice(alex), CancellationToken.None);

        outcome.Should().Be(NoticeOutcome.Delivered);
        var thread = await db.Threads.Include(x => x.Participants).SingleAsync();
        thread.Kind.Should().Be("Notices");
        thread.Participants.Select(x => x.MemberId).Should().Equal(alex.Id);
        var message = await db.Messages.SingleAsync();
        message.ChatThreadId.Should().Be(thread.Id.Value);
        message.AgentName.Should().Be("Owl");
        message.AuthorType.Should().Be("Assistant");
        message.ReplyToMessageId.Should().BeNull();
        message.Text.Should().Be("The dentist moved to Monday.");
    }

    [Fact]
    public async Task The_same_delivery_key_writes_nothing_more()
    {
        var (service, db) = Create();

        await service.PublishNoticeAsync(Notice(alex), CancellationToken.None);
        var again = await service.PublishNoticeAsync(Notice(alex), CancellationToken.None);

        again.Should().Be(NoticeOutcome.Delivered);
        (await db.Messages.CountAsync()).Should().Be(1);
        (await service.HasNoticeAsync(household, "k1", CancellationToken.None)).Should().BeTrue();
        (await service.HasNoticeAsync(household, "other", CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task A_member_has_one_notices_thread_and_each_member_has_their_own()
    {
        var (service, db) = Create();

        await service.PublishNoticeAsync(Notice(alex, "k1"), CancellationToken.None);
        await service.PublishNoticeAsync(Notice(alex, "k2"), CancellationToken.None);
        await service.PublishNoticeAsync(Notice(sam, "k3"), CancellationToken.None);

        (await db.Threads.CountAsync()).Should().Be(2);
        var alexThread = await db.Threads.Where(x => x.CreatedByMemberId == alex.Id).Select(x => x.Id.Value).SingleAsync();
        (await db.Messages.CountAsync(x => x.ChatThreadId == alexThread)).Should().Be(2);
        (await db.Messages.CountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task A_recipient_who_is_not_a_signed_in_household_member_gets_nothing()
    {
        var (service, db) = Create();

        var stranger = await service.PublishNoticeAsync(new AgentNotice(household, Guid.NewGuid(), "Owl", "k1", "text"), CancellationToken.None);
        var otherHousehold = await service.PublishNoticeAsync(new AgentNotice(Guid.NewGuid(), alex.AuthUserId!.Value, "Owl", "k2", "text"), CancellationToken.None);

        stranger.Should().Be(NoticeOutcome.RecipientNotFound);
        otherHousehold.Should().Be(NoticeOutcome.RecipientNotFound);
        (await db.Threads.CountAsync()).Should().Be(0);
        (await db.Messages.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_blank_text_is_refused_and_nothing_is_stored(string text)
    {
        var (service, db) = Create();

        var outcome = await service.PublishNoticeAsync(Notice(alex, text: text), CancellationToken.None);

        outcome.Should().Be(NoticeOutcome.InvalidText);
        (await db.Messages.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task A_text_over_the_message_limit_is_refused()
    {
        var (service, _) = Create();

        var outcome = await service.PublishNoticeAsync(Notice(alex, text: new string('x', 4001)), CancellationToken.None);

        outcome.Should().Be(NoticeOutcome.InvalidText);
    }

    [Fact]
    public async Task Only_the_recipient_sees_the_thread_in_the_member_thread_list()
    {
        var (service, db) = Create();
        await service.PublishNoticeAsync(Notice(alex), CancellationToken.None);

        var thread = await db.Threads.AsNoTracking().Include(x => x.Participants).SingleAsync();

        thread.Participants.Any(x => x.MemberId == sam.Id).Should().BeFalse();
    }

    private sealed class Roster(Guid householdId, params HouseholdMember[] members) : IHouseholdReader
    {
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>(familyId == householdId ? members : null);

        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) => throw new NotSupportedException();
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>Commits the aggregates the way the host's event log writer does through the Chats commit participant.</summary>
    private sealed class SavingWriter(ChatsDbContext db) : IEventLogWriter
    {
        public async Task WriteAsync(IReadOnlyCollection<IAggregateRoot> aggregates, CancellationToken cancellationToken = default) =>
            await db.SaveChangesAsync(cancellationToken);
    }
}
