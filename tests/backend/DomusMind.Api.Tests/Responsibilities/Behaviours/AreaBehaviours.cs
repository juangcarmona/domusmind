using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Contracts.Tasks;
using FluentAssertions;

namespace DomusMind.Api.Tests.Responsibilities.Behaviours;

/// <summary>
/// Areas through the API of the composed application, on PostgreSQL. Each test checks a Structured Behaviour, from its Given to every
/// outcome of its Then, and the file cites it from a sidecar.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class AreaBehaviours(ComposedApp app)
{
    private const string Route = "/api/responsibility-domains";

    [Fact]
    public async Task A_new_Area_needs_only_a_name_and_starts_without_an_Owner()
    {
        var home = await Household.CreateAsync(app);

        var id = await CreateAsync(home, "  Finances ");

        var area = (await AreasAsync(home)).Should().ContainSingle().Subject;
        area.AreaId.Should().Be(id);
        area.Name.Should().Be("Finances");
        area.PrimaryOwnerId.Should().BeNull();
        area.SecondaryOwnerIds.Should().BeEmpty();
        (await AreasAsync(await Household.CreateAsync(app))).Should().BeEmpty();
    }

    [Fact]
    public async Task An_Area_can_be_created_with_its_colour_Owner_and_Support()
    {
        var home = await Household.CreateAsync(app);

        await CreateAsync(home, "School", new("School", home.Id, "#2F855A", home.Adult.MemberId, [home.Manager.MemberId]));

        var area = (await AreasAsync(home)).Single();
        (area.Color, area.PrimaryOwnerId, area.PrimaryOwnerName).Should().Be(("#2F855A", home.Adult.MemberId, "Marta"));
        area.SecondaryOwnerIds.Should().Equal(home.Manager.MemberId);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task An_Area_without_a_valid_name_is_not_created_or_renamed(string? name)
    {
        var home = await Household.CreateAsync(app);
        name ??= new string('a', 101);
        var id = await CreateAsync(home, new string('a', 100));

        await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync(Route, new CreateResponsibilityDomainRequest(name, home.Id)));
        await IsRefusedAsync(home.Manager.Client.PatchAsJsonAsync($"{Route}/{id}/rename", new RenameResponsibilityDomainRequest(name)));

        (await AreasAsync(home)).Should().ContainSingle().Which.Name.Should().Be(new string('a', 100));
    }

    [Fact]
    public async Task Any_person_of_the_household_manages_its_Areas_and_nobody_else()
    {
        var home = await Household.CreateAsync(app);
        var other = await Household.CreateAsync(app);

        var id = await CreateAsync(home, "Pets", by: home.Adult);
        await SucceedsAsync(OwnerAsync(home, id, home.Adult.MemberId, home.Adult));
        await SucceedsAsync(home.Adult.Client.PatchAsJsonAsync($"{Route}/{id}/rename", new RenameResponsibilityDomainRequest("Animals")));

        await IsRefusedAsync(OwnerAsync(home, id, other.Adult.MemberId, other.Manager), HttpStatusCode.Forbidden);
        await IsRefusedAsync(other.Manager.Client.PostAsync($"{Route}/{id}/archive", null), HttpStatusCode.Forbidden);
        var area = (await AreasAsync(home)).Single();
        (area.Name, area.PrimaryOwnerId).Should().Be(("Animals", home.Adult.MemberId));
    }

    [Fact]
    public async Task An_Area_has_one_Owner_and_a_new_one_replaces_the_last()
    {
        var home = await Household.CreateAsync(app);
        var id = await CreateAsync(home, "Food");

        await SucceedsAsync(OwnerAsync(home, id, home.Manager.MemberId));
        (await AreasAsync(home)).Single().PrimaryOwnerId.Should().Be(home.Manager.MemberId);

        await SucceedsAsync(OwnerAsync(home, id, home.Adult.MemberId));
        (await AreasAsync(home)).Single().PrimaryOwnerId.Should().Be(home.Adult.MemberId);

        await SucceedsAsync(TransferAsync(home, id, home.Manager.MemberId));
        var area = (await AreasAsync(home)).Single();
        area.PrimaryOwnerId.Should().Be(home.Manager.MemberId);
        area.SecondaryOwnerIds.Should().BeEmpty();
        area.IsArchived.Should().BeFalse();
    }

    [Fact]
    public async Task Someone_who_is_not_a_person_of_the_household_does_not_own_or_support_an_Area()
    {
        var home = await Household.CreateAsync(app);
        var outsider = (await Household.CreateAsync(app)).Adult.MemberId;
        var pet = await PetAsync(home);
        var id = await CreateAsync(home, "Garden");
        await SucceedsAsync(OwnerAsync(home, id, home.Adult.MemberId));

        foreach (var someone in new[] { outsider, pet, Guid.NewGuid() })
        {
            await IsRefusedAsync(OwnerAsync(home, id, someone));
            await IsRefusedAsync(TransferAsync(home, id, someone));
            await IsRefusedAsync(SupportAsync(home, id, someone));
            await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync(Route, new CreateResponsibilityDomainRequest("Car", home.Id, null, someone)));
        }

        var area = (await AreasAsync(home)).Should().ContainSingle().Subject;
        area.PrimaryOwnerId.Should().Be(home.Adult.MemberId);
        area.SecondaryOwnerIds.Should().BeEmpty();
    }

    [Fact]
    public async Task Support_is_added_once_and_removed_without_touching_the_rest()
    {
        var home = await Household.CreateAsync(app);
        var id = await CreateAsync(home, "School");
        await SucceedsAsync(OwnerAsync(home, id, home.Manager.MemberId));

        await SucceedsAsync(SupportAsync(home, id, home.Adult.MemberId));
        await SucceedsAsync(SupportAsync(home, id, home.Child.MemberId));
        await IsRefusedAsync(SupportAsync(home, id, home.Adult.MemberId), HttpStatusCode.Conflict);
        await IsRefusedAsync(SupportAsync(home, id, home.Manager.MemberId));
        var area = (await AreasAsync(home)).Single();
        area.PrimaryOwnerId.Should().Be(home.Manager.MemberId);
        area.SecondaryOwnerIds.Should().BeEquivalentTo([home.Adult.MemberId, home.Child.MemberId]);

        await SucceedsAsync(home.Manager.Client.DeleteAsync($"{Route}/{id}/secondary-owners/{home.Adult.MemberId}"));
        area = (await AreasAsync(home)).Single();
        area.PrimaryOwnerId.Should().Be(home.Manager.MemberId);
        area.SecondaryOwnerIds.Should().Equal(home.Child.MemberId);
    }

    [Fact]
    public async Task A_Support_person_who_becomes_the_Owner_stops_being_Support()
    {
        var home = await Household.CreateAsync(app);
        var id = await CreateAsync(home, "Finances");
        await SucceedsAsync(SupportAsync(home, id, home.Adult.MemberId));

        await SucceedsAsync(OwnerAsync(home, id, home.Adult.MemberId));

        var area = (await AreasAsync(home)).Single();
        area.PrimaryOwnerId.Should().Be(home.Adult.MemberId);
        area.SecondaryOwnerIds.Should().BeEmpty();
    }

    [Fact]
    public async Task An_archived_Area_leaves_the_active_ones_and_is_kept()
    {
        var home = await Household.CreateAsync(app);
        var id = await CreateAsync(home, "Moving house");
        var kept = await CreateAsync(home, "Food");

        await SucceedsAsync(home.Manager.Client.PostAsync($"{Route}/{id}/archive", null));

        (await AreasAsync(home)).Should().ContainSingle(area => area.AreaId == kept);
        (await AreasAsync(home, archived: true)).Should().ContainSingle().Which.Should()
            .Match<HouseholdAreaItem>(area => area.AreaId == id && area.IsArchived && area.Name == "Moving house");
    }

    [Fact]
    public async Task A_task_in_an_Area_does_not_change_who_owns_it()
    {
        var home = await Household.CreateAsync(app);
        var id = await CreateAsync(home, "School", new("School", home.Id, null, home.Adult.MemberId, [home.Child.MemberId]));
        var before = (await AreasAsync(home)).Single();

        await SucceedsAsync(home.Manager.Client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Buy notebooks", home.Id, null, null, null, null, id, home.Manager.MemberId)));

        var tasks = (await home.Manager.Client.GetFromJsonAsync<EnrichedTimelineResponse>($"/api/families/{home.Id}/timeline/enriched?types=Task"))!;
        tasks.Groups.SelectMany(group => group.Entries).Should().ContainSingle().Which.AreaId.Should().Be(id);
        (await AreasAsync(home)).Single().Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task An_Area_changes_its_colour()
    {
        var home = await Household.CreateAsync(app);
        var id = await CreateAsync(home, "Food");

        await SucceedsAsync(home.Manager.Client.PatchAsJsonAsync($"{Route}/{id}/color", new UpdateResponsibilityDomainColorRequest("#2F855A")));
        await IsRefusedAsync(home.Manager.Client.PatchAsJsonAsync($"{Route}/{id}/color", new UpdateResponsibilityDomainColorRequest("green")));

        (await AreasAsync(home)).Single().Color.Should().Be("#2F855A");
    }

    private static async Task<Guid> CreateAsync(Household home, string name, CreateResponsibilityDomainRequest? request = null, Person? by = null)
    {
        using var response = await (by ?? home.Manager).Client.PostAsJsonAsync(Route, request ?? new(name, home.Id));
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<CreateResponsibilityDomainResponse>())!.ResponsibilityDomainId;
    }

    private static async Task<IReadOnlyCollection<HouseholdAreaItem>> AreasAsync(Household home, bool archived = false) =>
        (await home.Manager.Client.GetFromJsonAsync<HouseholdAreasResponse>($"{Route}?familyId={home.Id}&archivedOnly={archived}"))!.Areas;

    private static Task<HttpResponseMessage> OwnerAsync(Household home, Guid area, Guid person, Person? by = null) =>
        (by ?? home.Manager).Client.PostAsJsonAsync($"{Route}/{area}/primary-owner", new AssignPrimaryOwnerRequest(person));

    private static Task<HttpResponseMessage> TransferAsync(Household home, Guid area, Guid person) =>
        home.Manager.Client.PostAsJsonAsync($"{Route}/{area}/transfer", new TransferResponsibilityRequest(person));

    private static Task<HttpResponseMessage> SupportAsync(Household home, Guid area, Guid person) =>
        home.Manager.Client.PostAsJsonAsync($"{Route}/{area}/secondary-owners", new AssignSecondaryOwnerRequest(person));

    private static async Task<Guid> PetAsync(Household home)
    {
        using var response = await home.Manager.Client.PostAsJsonAsync($"/api/families/{home.Id}/members", new AddMemberRequest("Toby", "Pet"));
        response.IsSuccessStatusCode.Should().BeTrue(await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("memberId").GetGuid();
    }

    private static async Task SucceedsAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task IsRefusedAsync(Task<HttpResponseMessage> request, HttpStatusCode reason = HttpStatusCode.BadRequest)
    {
        using var response = await request;
        response.StatusCode.Should().Be(reason, await response.Content.ReadAsStringAsync());
    }
}
