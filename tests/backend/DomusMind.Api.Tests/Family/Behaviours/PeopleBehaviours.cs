using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Calendar.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Family.Behaviours;

/// <summary>
/// The household and its people through the API of the composed application, on PostgreSQL. Each test checks a Structured Behaviour,
/// from its Given to every outcome of its Then, and the file cites it from a sidecar.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class PeopleBehaviours(ComposedApp app)
{
    [Fact]
    public async Task A_new_household_has_a_stable_identity_and_only_its_creator_who_manages_it()
    {
        var newcomer = Household.SignIn(app, Guid.NewGuid());

        using var created = await newcomer.PostAsJsonAsync("/api/families", new CreateFamilyRequest("  The Garcias ", "en"));

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await created.Content.ReadFromJsonAsync<CreateFamilyResponse>())!.FamilyId;
        (await newcomer.GetFromJsonAsync<JsonElement>($"/api/families/{id}/members")).GetArrayLength().Should().Be(0, "nobody is named yet");
        await SucceedsAsync(newcomer.PostAsJsonAsync($"/api/families/{id}/onboarding", new CompleteOnboardingRequest("Ana", null, null)));
        var ana = (await PeopleAsync(newcomer, id)).Should().ContainSingle().Subject;
        (ana.Name, ana.Role, ana.IsManager, ana.IsCurrentUser).Should().Be(("Ana", "Adult", true, true));
        var family = await newcomer.GetFromJsonAsync<JsonElement>("/api/families/mine");
        (family.GetProperty("familyId").GetGuid(), family.GetProperty("name").GetString()).Should().Be((id, "The Garcias"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task A_household_without_a_valid_name_is_not_created(string? name)
    {
        var newcomer = Household.SignIn(app, Guid.NewGuid());

        await IsRefusedAsync(newcomer.PostAsJsonAsync("/api/families", new CreateFamilyRequest(name!, "en")));
        await IsRefusedAsync(newcomer.PostAsJsonAsync("/api/families", new CreateFamilyRequest(new string('a', 101), "en")));

        await IsRefusedAsync(newcomer.GetAsync("/api/families/mine"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_household_is_set_up_once_and_nobody_becomes_a_manager_by_repeating_it()
    {
        var home = await Household.CreateAsync(app);

        foreach (var person in new[] { home.Child, home.Adult, home.Manager })
            await IsRefusedAsync(person.Client.PostAsJsonAsync($"/api/families/{home.Id}/onboarding",
                new CompleteOnboardingRequest("Myself again", null, null)), HttpStatusCode.Conflict);

        var people = await PeopleAsync(home);
        people.Should().HaveCount(3);
        people.Where(person => person.IsManager).Should().ContainSingle().Which.MemberId.Should().Be(home.Manager.MemberId);
    }

    [Theory]
    [InlineData("Adult", true)]
    [InlineData("Adult", false)]
    [InlineData("Child", false)]
    [InlineData("Pet", false)]
    public async Task A_manager_adds_a_person_or_a_pet_with_its_own_identity(string role, bool manager)
    {
        var home = await Household.CreateAsync(app);

        var id = await AddAsync(home, "Lucia", role, manager, new DateOnly(2015, 4, 2));

        var people = await PeopleAsync(home);
        people.Select(person => person.MemberId).Should().HaveCount(4).And.OnlyHaveUniqueItems();
        var added = people.Single(person => person.MemberId == id);
        (added.Name, added.Role, added.IsManager, added.BirthDate).Should().Be(("Lucia", role, manager, new DateOnly(2015, 4, 2)));
    }

    [Fact]
    public async Task Only_a_manager_adds_people_and_pets()
    {
        var home = await Household.CreateAsync(app);
        var stranger = (await Household.CreateAsync(app)).Manager;

        foreach (var person in new[] { home.Adult, home.Child, stranger })
        {
            foreach (var role in new[] { "Adult", "Pet" })
                await IsRefusedAsync(person.Client.PostAsJsonAsync(Members(home), new AddMemberRequest("Rex", role)), HttpStatusCode.Forbidden);
            await IsRefusedAsync(person.Client.PostAsJsonAsync(Members(home), new AddMemberRequest("Boss", "Adult", null, true)), HttpStatusCode.Forbidden);
        }

        (await PeopleAsync(home)).Should().HaveCount(3);
    }

    [Fact]
    public async Task A_person_without_a_valid_name_role_or_birth_date_is_not_added()
    {
        var home = await Household.CreateAsync(app);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        foreach (var request in new AddMemberRequest[]
        {
            new("Rex", "Robot"), new("Rex", "Caregiver"), new("Rex", ""), new(" ", "Child"), new(new string('a', 101), "Child"),
            new("Lucia", "Child", null, true), new("Rex", "Pet", null, true), new("Lucia", "Child", today.AddDays(2)),
        })
            await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync(Members(home), request));

        (await PeopleAsync(home)).Should().HaveCount(3);
    }

    [Fact]
    public async Task Nobody_joins_a_household_that_does_not_exist()
    {
        var home = await Household.CreateAsync(app);

        using var response = await home.Manager.Client.PostAsJsonAsync($"/api/families/{Guid.NewGuid()}/members", new AddMemberRequest("Lucia", "Child"));

        response.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_manager_changes_the_name_role_and_birth_date_of_a_person()
    {
        var home = await Household.CreateAsync(app);

        await SucceedsAsync(UpdateAsync(home, home.Manager, home.Child, new("Juan Antonio", "Adult", new DateOnly(2008, 5, 1), true)));

        var changed = await PersonAsync(home, home.Child);
        (changed.Name, changed.Role, changed.BirthDate, changed.IsManager).Should().Be(("Juan Antonio", "Adult", new DateOnly(2008, 5, 1), true));
        await IsRefusedAsync(UpdateAsync(home, home.Manager, home.Child, new("Juan Antonio", "Child", null, true)));
    }

    [Fact]
    public async Task A_person_changes_their_own_name_and_birth_date_but_not_their_role()
    {
        var home = await Household.CreateAsync(app);

        await SucceedsAsync(UpdateAsync(home, home.Child, home.Child, new("Juan", "Child", new DateOnly(2014, 1, 9), false)));

        var child = await PersonAsync(home, home.Child);
        (child.Name, child.Role, child.BirthDate).Should().Be(("Juan", "Child", new DateOnly(2014, 1, 9)));
        await IsRefusedAsync(UpdateAsync(home, home.Child, home.Child, new("Juan", "Adult", null, false)), HttpStatusCode.Forbidden);
        await IsRefusedAsync(UpdateAsync(home, home.Adult, home.Adult, new("Marta", "Adult", null, true)), HttpStatusCode.Forbidden);
        (await PersonAsync(home, home.Child)).Should().BeEquivalentTo(child);
        (await PersonAsync(home, home.Adult)).IsManager.Should().BeFalse();
    }

    [Fact]
    public async Task Someone_who_is_not_a_manager_does_not_change_another_person()
    {
        var home = await Household.CreateAsync(app);
        var stranger = (await Household.CreateAsync(app)).Manager;

        foreach (var person in new[] { home.Adult, stranger })
        {
            await IsRefusedAsync(UpdateAsync(home, person, home.Child, new("Other", "Child", null, false)), HttpStatusCode.Forbidden);
            await IsRefusedAsync(ProfileAsync(home, person, home.Child, new("Other", null, null, null, null, null)), HttpStatusCode.Forbidden);
        }

        var child = await PersonAsync(home, home.Child);
        (child.Name, child.PreferredName).Should().Be(("Juanito", null));
    }

    [Fact]
    public async Task A_birth_date_that_is_not_in_the_past_is_refused()
    {
        var home = await Household.CreateAsync(app);
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);

        await IsRefusedAsync(UpdateAsync(home, home.Manager, home.Child, new("Juanito", "Child", tomorrow, false)));
        await IsRefusedAsync(UpdateAsync(home, home.Child, home.Child, new("Juanito", "Child", tomorrow, false)));

        (await PersonAsync(home, home.Child)).BirthDate.Should().BeNull();
    }

    [Fact]
    public async Task A_person_or_a_manager_updates_a_profile()
    {
        var home = await Household.CreateAsync(app);

        await SucceedsAsync(ProfileAsync(home, home.Child, home.Child, new("Juani", "600 000 001", "juani@example.test", "Football on Mondays", null, null)));
        var own = await DetailAsync(home, home.Child);
        (own.PreferredName, own.PrimaryPhone, own.PrimaryEmail, own.HouseholdNote)
            .Should().Be(("Juani", "600 000 001", "juani@example.test", "Football on Mondays"));

        await SucceedsAsync(ProfileAsync(home, home.Manager, home.Child, new("Juani", "600 000 002", null, null, null, null)));
        (await DetailAsync(home, home.Child)).PrimaryPhone.Should().Be("600 000 002");
    }

    [Fact]
    public async Task The_directory_lists_adults_children_and_pets_with_managers_first_and_then_by_name()
    {
        var home = await Household.CreateAsync(app);
        await AddAsync(home, "Rex", "Pet");
        await AddAsync(home, "Bruno", "Adult");
        await AddAsync(home, "Diego", "Child");
        await AddAsync(home, "Zoe", "Adult", manager: true);
        await AddAsync(home, "Coco", "Pet");

        var people = await PeopleAsync(home.Adult.Client, home.Id);

        people.Select(person => person.Name).Should().Equal("Juan Padre", "Zoe", "Bruno", "Marta", "Diego", "Juanito", "Coco", "Rex");
    }

    [Fact]
    public async Task The_directory_says_what_the_viewer_may_do_with_each_person()
    {
        var home = await Household.CreateAsync(app);
        var bruno = await AddAsync(home, "Bruno", "Adult");
        var rex = await AddAsync(home, "Rex", "Pet");

        var manager = await PeopleAsync(home);
        manager.Should().OnlyContain(person => person.CanEdit);
        manager.Where(person => person.CanGrantAccess).Select(person => person.MemberId).Should().Equal(bruno);

        var child = await PeopleAsync(home.Child.Client, home.Id);
        child.Should().NotContain(person => person.CanGrantAccess);
        child.Where(person => person.CanEdit).Select(person => person.MemberId).Should().Equal(home.Child.MemberId);
        child.Select(person => person.MemberId).Should().Contain(rex);
    }

    [Fact]
    public async Task A_pet_joins_plans_and_does_not_coordinate_work()
    {
        var home = await Household.CreateAsync(app);
        var rex = await AddAsync(home, "Rex", "Pet");

        await home.PlanAsync(home.Manager, rex);
        await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Walk", home.Id, null, null, null, null, null, rex)));
        await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync("/api/responsibility-domains", new CreateResponsibilityDomainRequest("Garden", home.Id, null, rex)));

        var week = (await home.Manager.Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{home.Id}/weekly-grid?weekStart={Household.Day:yyyy-MM-dd}"))!;
        week.Members.Select(row => row.MemberId).Should().NotContain(rex).And.Contain(home.Child.MemberId);
        week.SharedCells.SelectMany(cell => cell.Events).Should().ContainSingle("a plan only for a pet is not lost").Which.Title.Should().Be("Dentist");
    }

    [Fact]
    public async Task Work_does_not_change_the_people_of_the_household()
    {
        var home = await Household.CreateAsync(app);
        var before = await PeopleAsync(home);

        await home.PlanAsync(home.Manager, home.Child.MemberId);
        await SucceedsAsync(home.Manager.Client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Homework", home.Id, null, null, null, null, null, home.Child.MemberId)));
        await SucceedsAsync(home.Manager.Client.PostAsJsonAsync("/api/responsibility-domains", new CreateResponsibilityDomainRequest("Garden", home.Id, null, home.Adult.MemberId)));

        (await PeopleAsync(home)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task A_manager_sets_the_name_and_the_week_for_everyone_and_nobody_else_does()
    {
        var home = await Household.CreateAsync(app);
        var settings = new UpdateFamilySettingsRequest("Casa Garcia", "es", "monday", "dd/MM/yyyy", "Europe/Madrid");

        await SucceedsAsync(home.Manager.Client.PutAsJsonAsync($"/api/families/{home.Id}/settings", settings));
        foreach (var person in new[] { home.Adult, home.Child })
            await IsRefusedAsync(person.Client.PutAsJsonAsync($"/api/families/{home.Id}/settings", settings with { Name = "Mine", FirstDayOfWeek = "sunday" }), HttpStatusCode.Forbidden);

        var seen = await home.Child.Client.GetFromJsonAsync<JsonElement>("/api/families/mine");
        string?[] shown = [.. new[] { "name", "primaryLanguageCode", "firstDayOfWeek", "dateFormatPreference", "timeZoneId" }.Select(key => seen.GetProperty(key).GetString())];
        shown.Should().Equal("Casa Garcia", "es", "monday", "dd/MM/yyyy", "Europe/Madrid");
    }

    private static string Members(Household home) => $"/api/families/{home.Id}/members";

    private static async Task<Guid> AddAsync(Household home, string name, string role, bool manager = false, DateOnly? birthDate = null)
    {
        using var response = await home.Manager.Client.PostAsJsonAsync(Members(home), new AddMemberRequest(name, role, birthDate, manager));
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AddMemberResponse>())!.MemberId;
    }

    private static Task<HttpResponseMessage> UpdateAsync(Household home, Person by, Person person, UpdateMemberRequest details) =>
        by.Client.PutAsJsonAsync($"{Members(home)}/{person.MemberId}", details);

    private static Task<HttpResponseMessage> ProfileAsync(Household home, Person by, Person person, UpdateMemberProfileRequest profile) =>
        by.Client.PatchAsJsonAsync($"{Members(home)}/{person.MemberId}/profile", profile);

    private static Task<MemberDirectoryItemResponse[]> PeopleAsync(Household home) => PeopleAsync(home.Manager.Client, home.Id);

    private static async Task<MemberDirectoryItemResponse[]> PeopleAsync(HttpClient client, Guid family) =>
        (await client.GetFromJsonAsync<MemberDirectoryItemResponse[]>($"/api/families/{family}/members", Household.Json))!;

    private static async Task<MemberDirectoryItemResponse> PersonAsync(Household home, Person person) =>
        (await PeopleAsync(home)).Single(entry => entry.MemberId == person.MemberId);

    private static async Task<MemberDetailResponse> DetailAsync(Household home, Person person) =>
        (await home.Manager.Client.GetFromJsonAsync<MemberDetailResponse>($"{Members(home)}/{person.MemberId}", Household.Json))!;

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
