using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Api.Tests.Operation;

/// <summary>BR-HOME-ACCESS reading: a household manager sees what can be read and done, by whom, and that Telegram keeps images and answers, then opens the home.</summary>
public sealed class HomeOpeningTests
{
    private static async Task<(OperationFixture Fixture, Guid Connection)> WithHomeAsync(bool open = false)
    {
        var fixture = await OperationFixture.CreateAsync();
        var home = HomeSeed.Ready(open: open);
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        return (fixture, home.Id);
    }

    [Fact]
    public async Task The_disclosure_states_what_can_be_read_and_done_by_whom_and_that_telegram_keeps_images_and_answers()
    {
        var (fixture, _) = await WithHomeAsync();
        await using var _f = fixture;

        var homes = await new ListHomes.Handler(fixture.Db, new FakeMembers()).Handle(new ListHomes.Query(FakeMembers.FamilyId, FakeMembers.ManagerUser), CancellationToken.None);

        var text = string.Join("\n", homes.Disclosure.Statements);
        text.Should().Contain("read").And.Contain("every linked member").And.Contain("sensors").And.Contain("cameras");
        text.Should().Contain("one confirmation").And.Contain("Only adults").And.Contain("security devices").And.Contain("Chats in the web app");
        text.Should().Contain("Telegram").And.Contain("images and answers").And.Contain("kept");
        homes.Disclosure.Revision.Should().NotBeNullOrWhiteSpace();
        homes.Homes.Should().ContainSingle().Which.OpenedToFamily.Should().BeFalse();
    }

    [Fact]
    public async Task A_manager_who_acknowledges_the_current_disclosure_opens_the_home_to_the_family()
    {
        var (fixture, id) = await WithHomeAsync();
        await using var _f = fixture;

        await new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.FamilyId, FakeMembers.ManagerUser, id, HomeDisclosure.Revision), CancellationToken.None);

        await using var db = fixture.Fresh();
        var stored = db.HomeAssistantConnections.Single(x => x.Id == id);
        stored.OpenedToFamily.Should().BeTrue();
        stored.OpenedFamilyId.Should().Be(FakeMembers.FamilyId);
    }

    [Fact]
    public async Task A_member_who_is_not_a_manager_cannot_open_the_home()
    {
        var (fixture, id) = await WithHomeAsync();
        await using var _f = fixture;

        var act = () => new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.FamilyId, FakeMembers.AdultUser, id, HomeDisclosure.Revision), CancellationToken.None);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.NotAManager);
        await using var db = fixture.Fresh();
        db.HomeAssistantConnections.Single(x => x.Id == id).OpenedToFamily.Should().BeFalse();
    }

    [Fact]
    public async Task Opening_without_the_current_disclosure_revision_is_refused()
    {
        var (fixture, id) = await WithHomeAsync();
        await using var _f = fixture;

        var act = () => new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.FamilyId, FakeMembers.ManagerUser, id, "stale"), CancellationToken.None);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.DisclosureNotAcknowledged);
    }

    [Fact]
    public async Task A_manager_of_another_household_cannot_open_this_home_for_themselves_by_guessing_its_identity()
    {
        var (fixture, id) = await WithHomeAsync();
        await using var _f = fixture;
        await new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.FamilyId, FakeMembers.ManagerUser, id, HomeDisclosure.Revision), CancellationToken.None);

        var act = () => new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.OtherFamilyId, FakeMembers.StrangerUser, id, HomeDisclosure.Revision), CancellationToken.None);

        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.HomeNotFound);
        await using var db = fixture.Fresh();
        db.HomeAssistantConnections.Single(x => x.Id == id).OpenedFamilyId.Should().Be(FakeMembers.FamilyId);
    }

    [Fact]
    public async Task Operator_assigns_a_configured_connection_once()
    {
        var (fixture, id) = await WithHomeAsync();
        await using var _f = fixture;
        await new AssignHomeConnection.Handler(fixture.Db).Handle(new AssignHomeConnection.Command(id, FakeMembers.FamilyId), CancellationToken.None);
        var act = () => new AssignHomeConnection.Handler(fixture.Db).Handle(new AssignHomeConnection.Command(id, FakeMembers.OtherFamilyId), CancellationToken.None);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.HomeAlreadyAssigned);
        await using var db = fixture.Fresh();
        db.HomeAssistantConnections.Single(x => x.Id == id).AssignedFamilyId.Should().Be(FakeMembers.FamilyId);
    }

    [Fact]
    public async Task An_unassigned_connection_cannot_be_opened()
    {
        var fixture = await OperationFixture.CreateAsync();
        await using var _f = fixture;
        var home = DomusMind.Modules.Operation.Domain.HomeAssistantConnection.Create(Guid.NewGuid(), Guid.NewGuid(), "Unassigned");
        fixture.Db.HomeAssistantConnections.Add(home);
        await fixture.Db.SaveChangesAsync();
        var act = () => new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.FamilyId, FakeMembers.ManagerUser, home.Id, HomeDisclosure.Revision), CancellationToken.None);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.HomeNotFound);
    }

    [Fact]
    public async Task Another_households_manager_cannot_open_an_assigned_connection_before_it_is_opened()
    {
        var (fixture, id) = await WithHomeAsync();
        await using var _f = fixture;
        var act = () => new OpenHome.Handler(fixture.Db, new FakeMembers(), fixture.Time)
            .Handle(new OpenHome.Command(FakeMembers.OtherFamilyId, FakeMembers.StrangerUser, id, HomeDisclosure.Revision), CancellationToken.None);
        (await act.Should().ThrowAsync<OperationException>()).Which.Code.Should().Be(OperationCodes.HomeNotFound);
    }

    [Fact]
    public async Task A_manager_closes_the_home_and_the_family_loses_every_read()
    {
        var (fixture, id) = await WithHomeAsync(open: true);
        await using var _f = fixture;

        await new CloseHome.Handler(fixture.Db, new FakeMembers()).Handle(new CloseHome.Command(FakeMembers.FamilyId, FakeMembers.ManagerUser, id), CancellationToken.None);

        await using var db = fixture.Fresh();
        db.HomeAssistantConnections.Single(x => x.Id == id).OpenedToFamily.Should().BeFalse();
    }
}
