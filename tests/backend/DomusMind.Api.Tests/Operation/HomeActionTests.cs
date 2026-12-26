using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// Slice 5, BR-HOME-ACCESS acting: every action is shown first and confirmed once by the member who asked, security devices
/// only by adults from Chats in the web app, one confirmation sends at most one action, and an unconfirmed result is
/// reported as unknown and never repeated.
/// </summary>
public sealed class HomeActionTests
{
    private static readonly Guid Pairing = Guid.Parse("00000000-0000-0000-0000-00000000b001");
    private static readonly Guid OtherPairing = Guid.Parse("00000000-0000-0000-0000-00000000b002");

    private static HomeAsker Web(Guid user) => new(FakeMembers.FamilyId, user, HomeChannel.WebChats);
    private static HomeAsker Telegram(Guid user, Guid? conversation = null) => new(FakeMembers.FamilyId, user, HomeChannel.Telegram, conversation ?? Pairing);

    private static HomeActions Actions(OperationFixture fixture, SimulatedHomeAssistant home, TestHouseholdProposalAdmission? admission = null) =>
        new(fixture.Fresh, home, home, new FakeMembers(), fixture.Time,
            Options.Create(new HomeActionOptions { ReportAttempts = 2, ReportInterval = TimeSpan.Zero, OfferLifetime = TimeSpan.FromMinutes(10) }),
            admission ?? new TestHouseholdProposalAdmission());

    private static async Task<(OperationFixture Fixture, SimulatedHomeAssistant Home, HomeActions Actions, HomeAssistantConnection Connection)> StartAsync(Action<HomeAssistantConnection>? change = null)
    {
        var fixture = await OperationFixture.CreateAsync();
        var connection = HomeSeed.Ready();
        change?.Invoke(connection);
        fixture.Db.HomeAssistantConnections.Add(connection);
        await fixture.Db.SaveChangesAsync();
        var home = HomeSeed.Simulated(fixture.Time);
        return (fixture, home, Actions(fixture, home), connection);
    }

    private static readonly HomeActionRequest TurnOffLights = new("Living room", "light", HomeActionVerb.TurnOff);

    [Fact]
    public async Task An_action_is_shown_first_and_nothing_is_sent_until_the_member_confirms()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;

        var offer = await actions.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None);

        offer.Status.Should().Be(HomeOfferStatus.Offered);
        offer.Offer!.Description.Should().Contain("Turn off").And.Contain("Living room").And.Contain("Main house");
        offer.Offer.Code.Should().MatchRegex("^[0-9a-f]{16}$");
        offer.Offer.ExpiresAt.Should().Be(fixture.Time.GetUtcNow().AddMinutes(10));
        home.Sent.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_stopped_household_cannot_offer_or_accept_an_existing_home_proposal(bool telegram)
    {
        var (fixture, home, _, _) = await StartAsync(); await using var _f = fixture;
        var admission = new TestHouseholdProposalAdmission();
        var actions = Actions(fixture, home, admission);
        var asker = telegram ? Telegram(FakeMembers.AdultUser) : Web(FakeMembers.AdultUser);
        var existing = (await actions.OfferAsync(asker, TurnOffLights, CancellationToken.None)).Offer!;

        admission.IsOpen = family => family != FakeMembers.FamilyId;

        (await actions.OfferAsync(asker, TurnOffLights, CancellationToken.None)).Status.Should().Be(HomeOfferStatus.NotAvailable);
        (await actions.ConfirmAsync(asker, existing.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NotSent);
        home.Sent.Should().BeEmpty();

        admission.IsOpen = _ => true;
        (await actions.ConfirmAsync(asker, existing.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.AlreadyUsed);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_stop_between_authorization_and_dispatch_does_not_send_the_claimed_home_action()
    {
        var (fixture, home, _, _) = await StartAsync(); await using var _f = fixture;
        var checks = 0;
        var admission = new TestHouseholdProposalAdmission();
        var actions = Actions(fixture, home, admission);
        var asker = Web(FakeMembers.AdultUser);
        var existing = (await actions.OfferAsync(asker, TurnOffLights, CancellationToken.None)).Offer!;
        admission.IsOpen = _ => ++checks == 1;

        var result = await actions.ConfirmAsync(asker, existing.Code, CancellationToken.None);

        result.Status.Should().Be(HomeConfirmStatus.NotSent);
        checks.Should().Be(2);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task The_member_who_asked_confirms_once_the_action_is_sent_once_and_the_device_state_is_reported()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None)).Offer!;

        var answer = await actions.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None);

        answer.Status.Should().Be(HomeConfirmStatus.Done);
        answer.Reported!.Value.Should().Be("off");
        home.Sent.Should().ContainSingle().Which.Should().Be((HomeSeed.LivingRoomLight, HomeActionVerb.TurnOff));
        await using var db = fixture.Fresh();
        var record = await db.HomeActionRecords.SingleAsync();
        record.State.Should().Be("Done");
        record.UserId.Should().Be(FakeMembers.ChildUser, "the home's history shows who asked");
        record.ReportedValue.Should().Be("off");
    }

    [Fact]
    public async Task Another_member_cannot_confirm_and_nothing_is_sent()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None)).Offer!;

        var answer = await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None);

        answer.Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_confirmation_is_only_valid_in_the_conversation_where_it_was_offered()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Telegram(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;

        (await actions.ConfirmAsync(Telegram(FakeMembers.AdultUser, OtherPairing), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        home.Sent.Should().BeEmpty();
        (await actions.ConfirmAsync(Telegram(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.Done);
        home.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_second_confirmation_of_the_same_offer_sends_nothing()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None)).Offer!;

        await actions.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None);
        var again = await actions.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None);

        again.Status.Should().Be(HomeConfirmStatus.AlreadyUsed);
        home.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task Two_confirmations_at_the_same_time_from_two_services_send_one_action()
    {
        var (fixture, home, first, _) = await StartAsync(); await using var _f = fixture;
        var second = Actions(fixture, home);
        var offer = (await first.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None)).Offer!;
        var gate = new TaskCompletionSource();
        home.BeforeSend = () => gate.Task.Wait(TimeSpan.FromSeconds(5));

        var one = Task.Run(() => first.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None));
        var two = Task.Run(() => second.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None));
        await Task.Delay(300);
        gate.SetResult();
        var answers = await Task.WhenAll(one, two);

        answers.Select(a => a.Status).Should().BeEquivalentTo([HomeConfirmStatus.Done, HomeConfirmStatus.AlreadyUsed]);
        home.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task When_the_device_does_not_report_the_new_state_the_result_is_unknown_and_the_action_is_never_sent_again()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        home.ReportsChange = false;
        var offer = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;

        var answer = await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None);
        var repeated = await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None);

        answer.Status.Should().Be(HomeConfirmStatus.ResultUnknown);
        repeated.Status.Should().Be(HomeConfirmStatus.AlreadyUsed);
        home.Sent.Should().HaveCount(1);
        await using var db = fixture.Fresh();
        (await db.HomeActionRecords.SingleAsync()).State.Should().Be("Unknown");
    }

    [Fact]
    public async Task A_lost_reply_is_an_unknown_result_not_a_failure_that_can_be_retried()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        home.LosesReply = true;
        var offer = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;

        var answer = await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None);

        answer.Status.Should().Be(HomeConfirmStatus.ResultUnknown);
        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.AlreadyUsed);
        home.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task Restriction_during_the_after_send_read_withholds_the_device_result()
    {
        var (fixture, home, actions, connection) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;
        home.DuringRead = () =>
        {
            if (home.Sent.Count == 0) return;
            using var db = fixture.Fresh();
            var current = db.HomeAssistantConnections.Include(x => x.Entities).Single(x => x.Id == connection.Id);
            current.RestrictEntity(HomeSeed.LivingRoomLight, true);
            db.SaveChanges();
        };

        var response = await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None);
        response.Status.Should().Be(HomeConfirmStatus.ResultUnknown);
        response.Reported.Should().BeNull();
        home.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task An_unreachable_home_gets_nothing_and_the_offer_can_still_be_confirmed_when_it_is_back()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;
        home.Unreachable = true;

        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NotSent);
        home.Sent.Should().BeEmpty();

        home.Unreachable = false;
        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.Done);
        home.Sent.Should().HaveCount(1);
    }

    [Fact]
    public async Task A_home_that_refuses_the_action_reports_not_sent()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        home.Rejects = true;
        var offer = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;

        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NotSent);
    }

    [Fact]
    public async Task A_security_device_is_refused_in_Telegram_even_between_adults_and_nothing_is_offered()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;

        var offer = await actions.OfferAsync(Telegram(FakeMembers.AdultUser), new("Garage", "door", HomeActionVerb.Open), CancellationToken.None);

        offer.Status.Should().Be(HomeOfferStatus.SecurityOnlyInWebChats);
        offer.Offer.Should().BeNull();
        await using var db = fixture.Fresh();
        (await db.HomeActionRecords.CountAsync()).Should().Be(0);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_child_cannot_ask_for_a_security_device_in_Chats_and_an_adult_can_after_one_confirmation()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var request = new HomeActionRequest("Garage", "door", HomeActionVerb.Open);

        (await actions.OfferAsync(Web(FakeMembers.ChildUser), request, CancellationToken.None)).Status.Should().Be(HomeOfferStatus.SecurityOnlyForAdults);
        var offer = await actions.OfferAsync(Web(FakeMembers.AdultUser), request, CancellationToken.None);
        offer.Status.Should().Be(HomeOfferStatus.Offered);
        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Offer!.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.Done);
        home.Sent.Should().ContainSingle().Which.Should().Be((HomeSeed.GarageDoor, HomeActionVerb.Open));
    }

    [Theory]
    [InlineData("scene")]
    [InlineData("script")]
    [InlineData("group")]
    [InlineData("lock")]
    public async Task Scenes_scripts_groups_and_locks_count_as_security_devices_whatever_the_manager_flagged(string kind)
    {
        var (fixture, home, actions, _) = await StartAsync(c =>
        {
            c.ObserveEntity("scene.movie_night");
            c.ClassifyEntity("scene.movie_night", "Living room", kind, securityDevice: false);
        });
        await using var _f = fixture;

        var offer = await actions.OfferAsync(Telegram(FakeMembers.AdultUser), new("Living room", kind, HomeActionVerb.TurnOn), CancellationToken.None);

        offer.Status.Should().Be(HomeOfferStatus.SecurityOnlyInWebChats);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_device_that_is_unknown_unclassified_or_restricted_cannot_be_offered()
    {
        var (fixture, home, actions, connection) = await StartAsync(c =>
        {
            c.ObserveEntity("light.new_lamp");
            c.RestrictEntity(HomeSeed.LivingRoomLight, true);
        });
        await using var _f = fixture;

        (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Status.Should().Be(HomeOfferStatus.NotAvailable);
        (await actions.OfferAsync(Web(FakeMembers.AdultUser), new("Hall", "light", HomeActionVerb.TurnOn), CancellationToken.None)).Status.Should().Be(HomeOfferStatus.NotAvailable);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task An_account_that_is_not_a_linked_member_cannot_ask_for_an_action()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;

        (await actions.OfferAsync(Web(Guid.NewGuid()), TurnOffLights, CancellationToken.None)).Status.Should().Be(HomeOfferStatus.NotAvailable);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Authority_is_checked_again_when_the_member_confirms()
    {
        var (fixture, home, actions, connection) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None)).Offer!;
        await using (var db = fixture.Fresh())
        {
            db.HomeAssistantConnections.Include(x => x.Entities).Single(x => x.Id == connection.Id).RestrictEntity(HomeSeed.LivingRoomLight, true);
            await db.SaveChangesAsync();
        }

        (await actions.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NotSent);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_device_reclassified_as_a_security_device_after_the_offer_is_refused_for_a_child_on_confirmation()
    {
        var (fixture, home, actions, connection) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.ChildUser), TurnOffLights, CancellationToken.None)).Offer!;
        await using (var db = fixture.Fresh())
        {
            db.HomeAssistantConnections.Include(x => x.Entities).Single(x => x.Id == connection.Id).ClassifyEntity(HomeSeed.LivingRoomLight, "Living room", "light", securityDevice: true);
            await db.SaveChangesAsync();
        }

        (await actions.ConfirmAsync(Web(FakeMembers.ChildUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NotSent);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Closing_the_home_after_the_offer_stops_the_action()
    {
        var (fixture, home, actions, connection) = await StartAsync(); await using var _f = fixture;
        var offer = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;
        await using (var db = fixture.Fresh())
        {
            db.HomeAssistantConnections.Single(x => x.Id == connection.Id).CloseToFamily();
            await db.SaveChangesAsync();
        }

        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), offer.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NotSent);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task Expiring_during_the_pre_send_read_does_not_claim_or_send()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var asker = Web(FakeMembers.AdultUser);
        var offer = (await actions.OfferAsync(asker, TurnOffLights, CancellationToken.None)).Offer!;
        fixture.Time.Advance(TimeSpan.FromMinutes(9));
        home.DuringRead = () => fixture.Time.Advance(TimeSpan.FromMinutes(1));

        var response = await actions.ConfirmAsync(asker, offer.Code, CancellationToken.None);

        response.Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        home.Reads.Should().Be(1);
        home.Sent.Should().BeEmpty();
        await using var db = fixture.Fresh();
        (await db.HomeActionRecords.SingleAsync()).State.Should().Be("Offered");
    }

    [Fact]
    public async Task An_offer_that_expired_or_was_cancelled_does_nothing()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;
        var expired = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;
        var cancelled = (await actions.OfferAsync(Web(FakeMembers.AdultUser), TurnOffLights, CancellationToken.None)).Offer!;
        (await actions.CancelAsync(Web(FakeMembers.AdultUser), cancelled.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.Cancelled);
        fixture.Time.Advance(TimeSpan.FromMinutes(11));

        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), expired.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), cancelled.Code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        home.Sent.Should().BeEmpty();
    }

    [Fact]
    public async Task A_code_that_was_never_offered_does_nothing()
    {
        var (fixture, home, actions, _) = await StartAsync(); await using var _f = fixture;

        foreach (var code in new[] { "0000000000000000", "not-a-code", "", new string('f', 400) })
            (await actions.ConfirmAsync(Web(FakeMembers.AdultUser), code, CancellationToken.None)).Status.Should().Be(HomeConfirmStatus.NoSuchOffer);
        home.Sent.Should().BeEmpty();
    }
}
