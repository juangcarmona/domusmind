using System.Net;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Chats.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

public sealed class MissedTriggerNoticeTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly Guid Brian = AgentApiHost.Brian;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task The_responsible_occurrence_owner_gets_one_private_notice_and_only_that_owner_can_retry()
    {
        var notices = new RecordingChats();
        var source = new FakeJobSource();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, Morning,
            configure: services => services.AddSingleton<IChatPublications>(notices));
        var trigger = await host.ReadyTriggerAsync(Alice);
        (await host.PostAsync($"/api/platform/triggers/{trigger}/owner", Alice, new { ownerId = Brian })).EnsureSuccessStatusCode();

        host.Clock!.SetUtcNow(Morning.AddHours(4));
        await host.TickAsync();
        await host.TickAsync();

        var run = (await host.OccurrencesAsync(Alice, trigger)).Should().ContainSingle().Which;
        var id = run.GetProperty("id").GetGuid();
        var notice = notices.Delivered.Should().ContainSingle().Which;
        notice.RecipientUserId.Should().Be(Brian);
        notice.DeliveryKey.Should().Be($"trigger-missed:{id:N}");
        notice.Text.Should().Contain("start window expired").And.Contain("could not determine")
            .And.Contain("Agents → Automations").And.Contain("Retry");
        run.GetProperty("grants").GetProperty("publication").GetBoolean().Should().BeFalse();
        run.GetProperty("delivery").GetString().Should().Be("none");
        source.Reads.Should().Be(0);
        notices.Sends.Should().Be(1);

        using var byCreator = await host.PostAsync($"/api/platform/triggers/occurrences/{id}/retry", Alice);
        byCreator.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var byOwner = await host.PostAsync($"/api/platform/triggers/occurrences/{id}/retry", Brian);
        byOwner.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task An_uncertain_delivery_is_checked_before_a_later_scheduler_pass_can_send_again()
    {
        var notices = new RecordingChats { LoseReceipt = true };
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning,
            configure: services => services.AddSingleton<IChatPublications>(notices));
        await host.ReadyTriggerAsync(Alice);
        host.Clock!.SetUtcNow(Morning.AddHours(4));

        await Assert.ThrowsAsync<TimeoutException>(() => host.TickAsync());
        notices.Delivered.Should().ContainSingle();

        await host.TickAsync();
        await host.TickAsync();
        notices.Sends.Should().Be(1);
        notices.Checks.Should().Be(2);
    }

    [Fact]
    public async Task A_responsible_owner_who_has_left_receives_no_notice_and_there_is_no_other_recipient()
    {
        var notices = new RecordingChats();
        var access = new Scope();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning,
            configure: services =>
            {
                services.AddSingleton<IChatPublications>(notices);
                services.AddSingleton<IUserFamilyAccessReader>(access);
            });
        await host.ReadyTriggerAsync(Alice);
        access.OwnerHasAccess = false;
        host.Clock!.SetUtcNow(Morning.AddHours(4));

        await host.TickAsync();
        await host.TickAsync();

        notices.Delivered.Should().BeEmpty();
        notices.Sends.Should().Be(0);
    }

    private sealed class Scope : IUserFamilyAccessReader
    {
        public bool OwnerHasAccess { get; set; } = true;
        public Task<Guid?> GetFamilyIdForUserAsync(Guid user, CancellationToken ct = default) =>
            Task.FromResult<Guid?>(user == Alice && OwnerHasAccess || user == Brian ? AgentApiHost.Household : null);
    }

    private sealed class RecordingChats : IChatPublications
    {
        public bool LoseReceipt { get; init; }
        public List<AgentNotice> Delivered { get; } = [];
        public int Sends { get; private set; }
        public int Checks { get; private set; }

        public Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken ct)
        {
            Sends++;
            Delivered.Add(notice);
            if (LoseReceipt) throw new TimeoutException("The acknowledgement was lost after the synthetic notice was written.");
            return Task.FromResult(NoticeOutcome.Delivered);
        }

        public Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken ct)
        {
            Checks++;
            return Task.FromResult(Delivered.Any(item => item.HouseholdId == householdId && item.DeliveryKey == deliveryKey));
        }
    }
}
