using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Triggers;
using FluentAssertions;

namespace DomusMind.Platform.Tests;

/// <summary>The default sink fans a publication out to every registered channel; with none, nothing is sent and it says so.</summary>
public sealed class ChannelPublicationSinkTests
{
    private static readonly Guid Household = Guid.NewGuid();
    private static readonly PublicationAudience Audience = new(Guid.NewGuid(), "Owl");

    private static Task<DeliveryReport> Send(params IPublicationChannel[] channels) =>
        new ChannelPublicationSink(channels).SendAsync(Household, "k", "text", Audience, CancellationToken.None);

    [Fact]
    public async Task With_no_channel_nothing_is_sent_and_the_cause_is_no_channel()
    {
        var report = await Send();

        report.Should().Be(new DeliveryReport(DeliveryOutcome.Failed, "no_channel"));
        (await new ChannelPublicationSink([]).CheckAsync(Household, "k", Audience, CancellationToken.None)).Should().Be(DeliveryCheck.NotDelivered);
    }

    [Fact]
    public async Task Every_channel_receives_the_same_key_text_and_audience()
    {
        var a = new Channel(); var b = new Channel();

        var report = await Send(a, b);

        report.Outcome.Should().Be(DeliveryOutcome.Delivered);
        a.Sent.Should().Equal(("k", "text", Audience));
        b.Sent.Should().Equal(("k", "text", Audience));
    }

    [Fact]
    public async Task One_failing_channel_makes_the_delivery_failed_and_one_uncertain_makes_it_uncertain()
    {
        var failed = await Send(new Channel(), new Channel { Next = new(DeliveryOutcome.Failed, "recipient_not_found") });
        var uncertain = await Send(new Channel { Next = new(DeliveryOutcome.Failed, "x") }, new Channel { Next = new(DeliveryOutcome.Uncertain, "timeout") });

        failed.Should().Be(new DeliveryReport(DeliveryOutcome.Failed, "recipient_not_found"));
        uncertain.Should().Be(new DeliveryReport(DeliveryOutcome.Uncertain, "timeout"));
    }

    [Fact]
    public async Task A_channel_that_throws_leaves_the_outcome_uncertain_and_the_others_still_run()
    {
        var other = new Channel();

        var report = await Send(new Channel { Throws = true }, other);

        report.Should().Be(new DeliveryReport(DeliveryOutcome.Uncertain, "sink_error"));
        other.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_check_is_delivered_only_when_every_channel_has_it_and_unknown_when_any_cannot_tell()
    {
        Task<DeliveryCheck> Check(params DeliveryCheck[] answers) =>
            new ChannelPublicationSink(answers.Select(x => (IPublicationChannel)new Channel { Check = x })).CheckAsync(Household, "k", Audience, CancellationToken.None);

        (await Check(DeliveryCheck.Delivered, DeliveryCheck.Delivered)).Should().Be(DeliveryCheck.Delivered);
        (await Check(DeliveryCheck.Delivered, DeliveryCheck.NotDelivered)).Should().Be(DeliveryCheck.NotDelivered);
        (await Check(DeliveryCheck.Delivered, DeliveryCheck.Unknown)).Should().Be(DeliveryCheck.Unknown);
    }

    [Fact]
    public async Task The_internal_chat_channel_writes_to_the_audience_and_reports_the_notice_outcome()
    {
        var chats = new FakeChats();
        var channel = new ChatsPublicationChannel(chats);

        var delivered = await channel.SendAsync(Household, "k", "text", Audience, CancellationToken.None);
        chats.Outcome = NoticeOutcome.RecipientNotFound;
        var missing = await channel.SendAsync(Household, "k2", "text", Audience, CancellationToken.None);
        chats.Outcome = NoticeOutcome.InvalidText;
        var invalid = await channel.SendAsync(Household, "k3", "text", Audience, CancellationToken.None);

        delivered.Outcome.Should().Be(DeliveryOutcome.Delivered);
        chats.Notices.First().Should().Be(new AgentNotice(Household, Audience.RecipientUserId, "Owl", "k", "text"));
        missing.Should().Be(new DeliveryReport(DeliveryOutcome.Failed, "recipient_not_found"));
        invalid.Should().Be(new DeliveryReport(DeliveryOutcome.Failed, "text_invalid"));
    }

    [Fact]
    public async Task The_internal_chat_channel_checks_by_delivery_key()
    {
        var chats = new FakeChats { Has = true };
        var channel = new ChatsPublicationChannel(chats);

        (await channel.CheckAsync(Household, "k", Audience, CancellationToken.None)).Should().Be(DeliveryCheck.Delivered);
        chats.Has = false;
        (await channel.CheckAsync(Household, "k", Audience, CancellationToken.None)).Should().Be(DeliveryCheck.NotDelivered);
    }

    [Fact]
    public async Task A_group_publication_selects_only_its_destination_and_private_publications_skip_it()
    {
        var privateChannel = new Channel { Check = DeliveryCheck.Unknown };
        var groupChannel = new Channel { Destination = PublicationDestination.TelegramFamilyGroup, Check = DeliveryCheck.Delivered };
        var sink = new ChannelPublicationSink([privateChannel, groupChannel]);
        var group = Audience with { Destination = PublicationDestination.TelegramFamilyGroup };

        (await sink.SendAsync(Household, "group", "shared Agenda", group, CancellationToken.None)).Outcome.Should().Be(DeliveryOutcome.Delivered);
        privateChannel.Sent.Should().BeEmpty();
        groupChannel.Sent.Should().Equal(("group", "shared Agenda", group));
        (await sink.CheckAsync(Household, "group", group, CancellationToken.None)).Should().Be(DeliveryCheck.Delivered);

        await sink.SendAsync(Household, "private", "private notice", Audience, CancellationToken.None);
        privateChannel.Sent.Should().Equal(("private", "private notice", Audience));
        groupChannel.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task An_unavailable_group_channel_cannot_fall_back_to_private_notices()
    {
        var privateChannel = new Channel();
        var sink = new ChannelPublicationSink([privateChannel]);
        var group = Audience with { Destination = PublicationDestination.TelegramFamilyGroup };

        (await sink.SendAsync(Household, "group", "shared Agenda", group, CancellationToken.None))
            .Should().Be(new DeliveryReport(DeliveryOutcome.Failed, "no_channel"));
        (await sink.CheckAsync(Household, "group", group, CancellationToken.None)).Should().Be(DeliveryCheck.NotDelivered);
        privateChannel.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task An_ambiguous_group_channel_configuration_sends_nothing()
    {
        var first = new Channel { Destination = PublicationDestination.TelegramFamilyGroup };
        var second = new Channel { Destination = PublicationDestination.TelegramFamilyGroup };
        var sink = new ChannelPublicationSink([first, second]);
        var group = Audience with { Destination = PublicationDestination.TelegramFamilyGroup };

        (await sink.SendAsync(Household, "group", "shared Agenda", group, CancellationToken.None))
            .Should().Be(new DeliveryReport(DeliveryOutcome.Failed, "ambiguous_channel"));
        (await sink.CheckAsync(Household, "group", group, CancellationToken.None)).Should().Be(DeliveryCheck.Unknown);
        first.Sent.Should().BeEmpty();
        second.Sent.Should().BeEmpty();
    }

    private sealed class Channel : IPublicationChannel
    {
        public PublicationDestination Destination { get; set; }
        public List<(string Key, string Text, PublicationAudience Audience)> Sent { get; } = [];
        public DeliveryReport Next { get; set; } = new(DeliveryOutcome.Delivered);
        public DeliveryCheck Check { get; set; } = DeliveryCheck.Delivered;
        public bool Throws { get; set; }

        public Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text, PublicationAudience audience, CancellationToken cancellationToken)
        {
            if (Throws) throw new InvalidOperationException("boom");
            Sent.Add((deliveryKey, text, audience));
            return Task.FromResult(Next);
        }

        public Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken cancellationToken) => Task.FromResult(Check);
    }

    private sealed class FakeChats : IChatPublications
    {
        public List<AgentNotice> Notices { get; } = [];
        public NoticeOutcome Outcome { get; set; } = NoticeOutcome.Delivered;
        public bool Has { get; set; }

        public Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken cancellationToken)
        {
            Notices.Add(notice);
            return Task.FromResult(Outcome);
        }

        public Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken) => Task.FromResult(Has);
    }
}
