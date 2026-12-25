using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// Slice 4: a member's read grant is linked to the family, the home opened to that family, and an entity that is classified
/// and not restricted. It is reached through the public Contracts port (<see cref="IHomeConversations"/>), never by reading
/// another module's schema.
/// </summary>
public sealed class HomeConversationReadTests
{
    private static HomeAsker Asker(Guid? user = null, Guid? family = null, HomeChannel channel = HomeChannel.WebChats) =>
        new(family ?? FakeMembers.FamilyId, user ?? FakeMembers.AdultUser, channel);

    private static HomeConversations Conversations(OperationFixture fixture, SimulatedHomeAssistant home) =>
        new(fixture.Fresh, home, home, new FakeMembers(), fixture.Time, Options.Create(new HomeActionOptions { ReportAttempts = 1, ReportInterval = TimeSpan.Zero }));

    private static async Task<HomeAssistantConnection> StoreAsync(OperationFixture fixture, HomeAssistantConnection connection)
    {
        fixture.Db.HomeAssistantConnections.Add(connection);
        await fixture.Db.SaveChangesAsync();
        return connection;
    }

    [Fact]
    public async Task A_linked_member_reads_value_unit_source_home_and_age_through_the_port()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await StoreAsync(fixture, HomeSeed.Ready());
        var simulated = HomeSeed.Simulated(fixture.Time);

        var answer = await Conversations(fixture, simulated).ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None);

        answer.Outcome.Should().Be(HomeReadOutcome.Available);
        answer.Reading.Should().BeEquivalentTo(new HomeReading("Main house", "Kitchen", "temperature", "21", "°C",
            HomeSeed.KitchenTemperature, fixture.Time.GetUtcNow().AddMinutes(-42), TimeSpan.FromMinutes(42)));
    }

    [Fact]
    public async Task An_account_that_is_not_a_linked_member_of_the_household_reads_nothing_and_the_home_is_not_called()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await StoreAsync(fixture, HomeSeed.Ready());
        var simulated = HomeSeed.Simulated(fixture.Time);

        var answer = await Conversations(fixture, simulated).ReadAsync(Asker(user: Guid.NewGuid()), new("Kitchen", "temperature"), CancellationToken.None);

        answer.Outcome.Should().Be(HomeReadOutcome.Unavailable);
        answer.Reading.Should().BeNull();
        simulated.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_home_opened_to_another_household_is_not_readable_by_this_one()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await StoreAsync(fixture, HomeSeed.Ready(family: FakeMembers.OtherFamilyId));
        var simulated = HomeSeed.Simulated(fixture.Time);

        var answer = await Conversations(fixture, simulated).ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None);

        answer.Outcome.Should().Be(HomeReadOutcome.Unavailable);
        simulated.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_home_that_no_manager_has_opened_is_not_readable()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await StoreAsync(fixture, HomeSeed.Ready(open: false));
        var simulated = HomeSeed.Simulated(fixture.Time);

        var answer = await Conversations(fixture, simulated).ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None);

        answer.Outcome.Should().Be(HomeReadOutcome.Unavailable);
        simulated.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_restricted_entity_is_not_readable_and_the_others_still_are()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var connection = HomeSeed.Ready();
        connection.RestrictEntity(HomeSeed.KitchenTemperature, true);
        await StoreAsync(fixture, connection);
        var simulated = HomeSeed.Simulated(fixture.Time);
        var conversations = Conversations(fixture, simulated);

        (await conversations.ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None)).Outcome.Should().Be(HomeReadOutcome.Unavailable);
        (await conversations.ReadAsync(Asker(), new("Living room", "light"), CancellationToken.None)).Outcome.Should().Be(HomeReadOutcome.Available);
    }

    [Fact]
    public async Task An_unreachable_home_is_unknown_and_never_a_guess()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await StoreAsync(fixture, HomeSeed.Ready());
        var simulated = HomeSeed.Simulated(fixture.Time);
        simulated.Unreachable = true;

        var answer = await Conversations(fixture, simulated).ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None);

        answer.Outcome.Should().Be(HomeReadOutcome.Unavailable);
        answer.Reason.Should().Be(HomeUnavailableReason.Unreachable);
    }

    [Fact]
    public async Task Two_homes_with_the_same_room_ask_which_one_and_a_name_chooses()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        await StoreAsync(fixture, HomeSeed.Ready(name: "Main house"));
        await StoreAsync(fixture, HomeSeed.Ready(name: "Lake house"));
        var simulated = HomeSeed.Simulated(fixture.Time);
        var conversations = Conversations(fixture, simulated);

        var ambiguous = await conversations.ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None);
        ambiguous.Outcome.Should().Be(HomeReadOutcome.Ambiguous);
        ambiguous.Homes.Should().BeEquivalentTo(["Main house", "Lake house"]);

        var chosen = await conversations.ReadAsync(Asker(), new("Kitchen", "temperature", "Lake house"), CancellationToken.None);
        chosen.Outcome.Should().Be(HomeReadOutcome.Available);
        chosen.Reading!.Home.Should().Be("Lake house");
    }

    [Fact]
    public async Task Closing_the_home_during_the_read_withholds_the_value()
    {
        await using var fixture = await OperationFixture.CreateAsync();
        var connection = await StoreAsync(fixture, HomeSeed.Ready());
        var simulated = HomeSeed.Simulated(fixture.Time);
        simulated.DuringRead = () =>
        {
            using var db = fixture.Fresh();
            db.HomeAssistantConnections.Single(x => x.Id == connection.Id).CloseToFamily();
            db.SaveChanges();
        };

        var answer = await Conversations(fixture, simulated).ReadAsync(Asker(), new("Kitchen", "temperature"), CancellationToken.None);

        answer.Outcome.Should().Be(HomeReadOutcome.Unavailable);
        answer.Reading.Should().BeNull();
    }
}
