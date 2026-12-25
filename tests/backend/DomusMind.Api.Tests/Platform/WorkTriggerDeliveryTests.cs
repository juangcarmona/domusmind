using System.Net;
using DomusMind.Modules.Chats.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The result of an operator-only job reaches only the member who created the trigger, in that member's Notices thread, written
/// by the agent that ran the job; nothing is sent to Telegram (BR-TRIGGER-IS-NOT-PUBLICATION, TERM-NOTICES-THREAD).
/// </summary>
public sealed class WorkTriggerDeliveryTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly Guid Brian = AgentApiHost.Brian;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);

    /// <summary>Brian creates the trigger; a draft is ready. The real default sink is used with a recording Chats.</summary>
    private async Task<(AgentApiHost Host, RecordingChats Chats, Guid Trigger, Guid Occurrence)> ReadyAsync(RecordingChats? chats = null)
    {
        chats ??= new RecordingChats();
        var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning, configure: s => s.AddSingleton<IChatPublications>(chats));
        var id = await host.ReadyTriggerAsync(Brian);
        await host.PostAsync($"/api/platform/triggers/{id}/grants", Brian, new { publication = true });
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();
        await host.AnswerNextAsync("The dentist visit moved to Monday.");
        await host.TickAsync();
        var occurrence = (await host.OccurrencesAsync(Brian, id)).Single();
        return (host, chats, id, occurrence.GetProperty("id").GetGuid());
    }

    private static string Publish(Guid occurrence) => $"/api/platform/triggers/occurrences/{occurrence}/publish";

    [Fact]
    public async Task Another_operator_who_publishes_sends_the_result_only_to_the_member_who_created_the_trigger()
    {
        var (host, chats, _, occurrence) = await ReadyAsync();
        await using var _h = host;

        var response = await host.PostAsync(Publish(occurrence), Alice);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var notice = chats.Notices.Should().ContainSingle().Subject;
        notice.RecipientUserId.Should().Be(Brian);
        notice.HouseholdId.Should().Be(AgentApiHost.Household);
        notice.AgentName.Should().Be("Owl");
        notice.Text.Should().Be("The dentist visit moved to Monday.");
        notice.DeliveryKey.Should().Be($"trigger-occurrence:{occurrence:N}");
    }

    [Fact]
    public async Task A_transfer_of_ownership_does_not_change_who_receives_the_result()
    {
        var (host, chats, id, occurrence) = await ReadyAsync();
        await using var _h = host;
        (await host.PostAsync($"/api/platform/triggers/{id}/owner", Brian, new { ownerId = Alice })).EnsureSuccessStatusCode();

        await host.PostAsync(Publish(occurrence), Brian);

        chats.Notices.Single().RecipientUserId.Should().Be(Brian);
    }

    [Fact]
    public async Task Publishing_twice_writes_one_notice()
    {
        var (host, chats, _, occurrence) = await ReadyAsync();
        await using var _h = host;

        await host.PostAsync(Publish(occurrence), Alice);
        await host.PostAsync(Publish(occurrence), Alice);

        chats.Notices.Should().HaveCount(1);
    }

    [Fact]
    public async Task When_the_creator_is_no_longer_in_the_household_the_delivery_fails_and_nobody_else_receives_it()
    {
        var chats = new RecordingChats { Outcome = NoticeOutcome.RecipientNotFound };
        var (host, _, id, occurrence) = await ReadyAsync(chats);
        await using var _h = host;

        await host.PostAsync(Publish(occurrence), Alice);

        var state = (await host.OccurrencesAsync(Brian, id)).Single();
        state.GetProperty("delivery").GetString().Should().Be("failed");
        state.GetProperty("deliveryCause").GetString().Should().Be("recipient_not_found");
        chats.Notices.Should().OnlyContain(n => n.RecipientUserId == Brian);
    }

    [Fact]
    public async Task A_delivery_the_notice_store_already_has_is_found_by_the_check_after_an_uncertain_send()
    {
        var chats = new RecordingChats { Throws = true };
        var (host, _, id, occurrence) = await ReadyAsync(chats);
        await using var _h = host;
        await host.PostAsync(Publish(occurrence), Alice);
        (await host.OccurrencesAsync(Brian, id)).Single().GetProperty("delivery").GetString().Should().Be("uncertain");

        chats.Throws = false;
        chats.Has = true;
        var found = await host.PostAsync(Publish(occurrence), Alice);

        found.StatusCode.Should().Be(HttpStatusCode.OK);
        (await host.OccurrencesAsync(Brian, id)).Single().GetProperty("delivery").GetString().Should().Be("delivered");
    }

    [Fact]
    public async Task Without_the_internal_chat_registered_the_delivery_reports_no_channel()
    {
        var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning);
        await using var _h = host;
        var id = await host.ReadyTriggerAsync(Brian);
        await host.PostAsync($"/api/platform/triggers/{id}/grants", Brian, new { publication = true });
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();
        await host.AnswerNextAsync("Summary.");
        await host.TickAsync();
        var occurrence = (await host.OccurrencesAsync(Brian, id)).Single();

        await host.PostAsync(Publish(occurrence.GetProperty("id").GetGuid()), Alice);

        var state = (await host.OccurrencesAsync(Brian, id)).Single();
        state.GetProperty("delivery").GetString().Should().Be("failed");
        state.GetProperty("deliveryCause").GetString().Should().Be("no_channel");
    }

    private sealed class RecordingChats : IChatPublications
    {
        public List<AgentNotice> Notices { get; } = [];
        public NoticeOutcome Outcome { get; set; } = NoticeOutcome.Delivered;
        public bool Has { get; set; }
        public bool Throws { get; set; }

        public Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken cancellationToken)
        {
            if (Throws) throw new TimeoutException();
            if (!Notices.Any(n => n.DeliveryKey == notice.DeliveryKey)) Notices.Add(notice);
            return Task.FromResult(Outcome);
        }

        public Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken) =>
            Task.FromResult(Has || Notices.Any(n => n.DeliveryKey == deliveryKey));
    }
}
