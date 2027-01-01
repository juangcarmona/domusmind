using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using FluentAssertions;
using DomusMind.Modules.Platform.Skills;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using DomusMind.Application.Abstractions.Security;

namespace DomusMind.Api.Tests.Family.Behaviours;

/// <summary>
/// Who can enter an installation and a household, through the API of the application in Production, on PostgreSQL. Each test checks a
/// Structured Behaviour, from its Given to every outcome of its Then, and the file cites it from a sidecar.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class AccessBehaviours(ComposedApp app)
{
    private static readonly ProviderAccount Luis = new("luis", "luis@example.test");

    [Fact]
    public async Task Only_the_operator_sets_up_an_installation_and_only_the_designated_person_claims_it()
    {
        await using var installation = await ProviderInstallation.StartAsync(app);

        await IsAsync(installation.SetUpAsync("visitor@example.test", null), HttpStatusCode.Forbidden);
        await IsAsync(installation.SetUpAsync("visitor@example.test", new string('x', 64)), HttpStatusCode.Forbidden);
        await IsAsync(installation.SetUpAsync(ProviderInstallation.Ana.Email, ComposedApp.SetupToken), HttpStatusCode.Created);
        await IsAsync(installation.SetUpAsync("other@example.test", ComposedApp.SetupToken), HttpStatusCode.Conflict);

        await IsAsync((await installation.SignInAsync(Luis)).GetAsync("/api/families/mine"), HttpStatusCode.Unauthorized);
        await IsAsync((await installation.SignInAsync(ProviderInstallation.Ana with { EmailVerified = false })).GetAsync("/api/families/mine"), HttpStatusCode.Unauthorized);
        var ana = await installation.SignInAsync(ProviderInstallation.Ana);
        await IsAsync(ana.GetAsync("/api/families/mine"), HttpStatusCode.NotFound);
        await IsAsync(ana.SendAsync(HttpMethod.Post, "/api/families", new CreateFamilyRequest("The Garcias", "en")), HttpStatusCode.Created);
    }

    [Fact]
    public async Task An_account_of_the_provider_gives_no_access_by_itself()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis");
        await ana.InvitationAsync(family, person, Luis.Email);

        var luis = await installation.SignInAsync(Luis);

        await IsAsync(luis.GetAsync("/api/families/mine"), HttpStatusCode.Unauthorized);
        await IsAsync(luis.GetAsync($"/api/families/{family}/members"), HttpStatusCode.Unauthorized);
        await IsAsync(luis.AcceptAsync(new string('0', 64)), HttpStatusCode.BadRequest);
        await IsAsync(luis.SendAsync(HttpMethod.Post, "/api/auth/login", new { email = Luis.Email, password = "Synthetic-Passw0rd!" }), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_person_accepts_an_invitation_with_the_verified_email_once()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis");
        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.NoAccess);

        var link = await ana.InvitationAsync(family, person, Luis.Email);

        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.InvitedOrProvisioned);
        (await ana.PeopleAsync(family)).Single(entry => entry.MemberId == person).ExternalIdentityBound.Should().BeFalse();
        await IsAsync((await installation.SignInAsync(Luis with { EmailVerified = false })).AcceptAsync(link), HttpStatusCode.BadRequest);
        await IsAsync((await installation.SignInAsync(new("eva", "eva@example.test"))).AcceptAsync(link), HttpStatusCode.BadRequest);

        var luis = await installation.SignInAsync(Luis);
        await IsAsync(luis.AcceptAsync(link), HttpStatusCode.NoContent);

        (await luis.PeopleAsync(family)).Single(entry => entry.IsCurrentUser).MemberId.Should().Be(person);
        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.Active);
        await IsAsync((await installation.SignInAsync(Luis with { Subject = "someone-else" })).AcceptAsync(link), HttpStatusCode.BadRequest);
        var later = await installation.SignInAsync(Luis with { Email = "new-address@example.test" });
        (await later.PeopleAsync(family)).Single(entry => entry.IsCurrentUser).MemberId.Should().Be(person, "the account keeps its person when its email changes");
    }

    [Fact]
    public async Task An_account_of_the_provider_belongs_to_one_person()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var link = await ana.InvitationAsync(family, await ana.AddAsync(family, "Luis"), Luis.Email);

        await IsAsync((await installation.SignInAsync(new(ProviderInstallation.Ana.Subject + "-2", ProviderInstallation.Ana.Email))).AcceptAsync(link), HttpStatusCode.BadRequest);
        await IsAsync(ana.InviteAsync(family, await ana.AddAsync(family, "Eva"), ProviderInstallation.Ana.Email), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_replaced_invitation_leaves_only_the_new_link()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis");
        var old = await ana.InvitationAsync(family, person, Luis.Email);

        await IsAsync(ana.InviteAsync(family, person, "other@example.test"), HttpStatusCode.Conflict);
        var link = await ana.InvitationAsync(family, person, Luis.Email);

        link.Should().NotBe(old);
        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.InvitedOrProvisioned);
        await IsAsync((await installation.SignInAsync(Luis)).AcceptAsync(old), HttpStatusCode.BadRequest);
        await IsAsync((await installation.SignInAsync(Luis)).AcceptAsync(link), HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task A_revoked_invitation_leaves_the_person_without_access_and_a_wrong_email_can_be_corrected()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis");
        var link = await ana.InvitationAsync(family, person, "lius@example.test");

        await IsAsync(ana.RevokeAsync(family, person), HttpStatusCode.NoContent);

        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.NoAccess);
        await IsAsync((await installation.SignInAsync(new("lius", "lius@example.test"))).AcceptAsync(link), HttpStatusCode.BadRequest);
        await IsAsync((await installation.SignInAsync(Luis)).AcceptAsync(await ana.InvitationAsync(family, person, Luis.Email)), HttpStatusCode.NoContent);
        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.Active);
    }

    [Fact]
    public async Task Disabled_access_ends_every_session_and_comes_back_with_the_same_account()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis");
        var luis = await installation.SignInAsync(Luis);
        await IsAsync(luis.AcceptAsync(await ana.InvitationAsync(family, person, Luis.Email)), HttpStatusCode.NoContent);
        await IsAsync(luis.GetAsync("/api/families/mine"), HttpStatusCode.OK);

        await IsAsync(AccessAsync(ana, family, person, "disable"), HttpStatusCode.OK);

        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.Disabled);
        await IsAsync(luis.GetAsync("/api/families/mine"), HttpStatusCode.Unauthorized);
        await IsAsync((await installation.SignInAsync(Luis)).GetAsync("/api/families/mine"), HttpStatusCode.Unauthorized);

        await IsAsync(AccessAsync(ana, family, person, "enable"), HttpStatusCode.OK);

        (await StatusAsync(ana, family, person)).Should().Be(MemberAccessStatus.Active);
        await IsAsync((await installation.SignInAsync(Luis)).GetAsync("/api/families/mine"), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Only_a_manager_administers_access_and_never_ends_their_own()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var (person, other) = (await ana.AddAsync(family, "Luis"), await ana.AddAsync(family, "Eva"));
        var luis = await installation.SignInAsync(Luis);
        await IsAsync(luis.AcceptAsync(await ana.InvitationAsync(family, person, Luis.Email)), HttpStatusCode.NoContent);
        var pending = await ana.InvitationAsync(family, other, "eva@example.test");
        var self = (await ana.PeopleAsync(family)).Single(entry => entry.IsCurrentUser).MemberId;

        await IsAsync(luis.InviteAsync(family, other, "eva@example.test"), HttpStatusCode.Forbidden);
        await IsAsync(luis.RevokeAsync(family, other), HttpStatusCode.Forbidden);
        foreach (var action in new[] { "disable", "enable" })
            await IsAsync(AccessAsync(luis, family, self, action), HttpStatusCode.Forbidden);
        await IsAsync(AccessAsync(ana, family, self, "disable"), HttpStatusCode.BadRequest);

        (await StatusAsync(ana, family, self)).Should().Be(MemberAccessStatus.Active);
        await IsAsync((await installation.SignInAsync(new("eva", "eva@example.test"))).AcceptAsync(pending), HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("Adult")]
    [InlineData("Child")]
    [InlineData("Pet")]
    public async Task A_manager_cannot_demote_another_manager(string role)
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis", manager: true);
        var luis = await installation.SignInAsync(Luis);
        await IsAsync(luis.AcceptAsync(await ana.InvitationAsync(family, person, Luis.Email)), HttpStatusCode.NoContent);

        await IsAsync(ana.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{person}",
            new UpdateMemberRequest("Luis", role, null, false)), HttpStatusCode.BadRequest);

        var member = (await luis.PeopleAsync(family)).Single(entry => entry.IsCurrentUser);
        (member.Role, member.IsManager).Should().Be(("Adult", true));
    }

    [Fact]
    public async Task A_manager_cannot_withdraw_another_managers_invitation_or_access()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis", manager: true);
        var link = await ana.InvitationAsync(family, person, Luis.Email);

        await IsAsync(ana.RevokeAsync(family, person), HttpStatusCode.Forbidden);
        await IsAsync(ana.InviteAsync(family, person, "other@example.test"), HttpStatusCode.Conflict);
        var luis = await installation.SignInAsync(Luis);
        await IsAsync(luis.AcceptAsync(link), HttpStatusCode.NoContent);

        installation.Service<IOptions<PlatformOperatorOptions>>().Value.UserIds.Add(await ana.AccountAsync());
        await IsAsync(AccessAsync(ana, family, person, "disable"), HttpStatusCode.BadRequest);
        await IsAsync(ana.RevokeAsync(family, person), HttpStatusCode.Forbidden);
        await IsAsync(ana.SendAsync(HttpMethod.Post, $"/api/families/{family}/leave", new { memberId = person }), HttpStatusCode.BadRequest);
        (await ana.PeopleAsync(family)).Count(entry => entry.IsManager && entry.AccessStatus == MemberAccessStatus.Active).Should().Be(2);
        await IsAsync(ana.InviteAsync(family, person, "other@example.test"), HttpStatusCode.Conflict);
        await IsAsync(luis.GetAsync("/api/families/mine"), HttpStatusCode.OK);
        await IsAsync((await installation.SignInAsync(Luis)).GetAsync("/api/families/mine"), HttpStatusCode.OK);
    }

    [Fact]
    public async Task An_invitation_cannot_take_over_a_managers_existing_local_account()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis", manager: true);
        await ana.InvitationAsync(family, person, Luis.Email);
        var account = (await ana.PeopleAsync(family)).Single(entry => entry.MemberId == person).AuthUserId!.Value;
        // Represent a local account that predates the switch to provider sign-in.
        using var scope = installation.Service<IServiceScopeFactory>().CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IAuthUserRepository>();
        await users.UpdatePasswordHashAsync(account, "synthetic-password-hash", default);
        await scope.ServiceProvider
            .GetRequiredService<IExternalIdentityAccess>().RevokeAsync(account, default);

        await IsAsync(ana.InviteAsync(family, person, "other@example.test"), HttpStatusCode.Conflict);
        (await ana.PeopleAsync(family)).Single(entry => entry.MemberId == person).LinkedEmail.Should().Be(Luis.Email);
    }

    [Fact]
    public async Task A_manager_cannot_reset_another_managers_local_password()
    {
        var home = await Household.CreateAsync(app);
        await IsAsync(home.Manager.Client.PutAsJsonAsync($"/api/families/{home.Id}/members/{home.Adult.MemberId}",
            new UpdateMemberRequest("Emil", "Adult", null, true)), HttpStatusCode.OK);
        await IsAsync(home.Manager.Client.PostAsync($"/api/families/{home.Id}/members/{home.Adult.MemberId}/regenerate-password", null),
            HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Two_simultaneous_resignations_leave_one_active_manager()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var first = (await ana.PeopleAsync(family)).Single().MemberId;
        var second = await ana.AddAsync(family, "Luis", manager: true);
        var luis = await installation.SignInAsync(Luis);
        await IsAsync(luis.AcceptAsync(await ana.InvitationAsync(family, second, Luis.Email)), HttpStatusCode.NoContent);

        var results = await Task.WhenAll(
            ana.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{first}", new UpdateMemberRequest("Ana", "Adult", null, false)),
            luis.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{second}", new UpdateMemberRequest("Luis", "Adult", null, false)));

        results.Select(response => response.StatusCode).Should().BeEquivalentTo(new[] { HttpStatusCode.OK, HttpStatusCode.BadRequest });
        (await ana.PeopleAsync(family)).Where(entry => entry.IsManager).Should().ContainSingle()
            .Which.AccessStatus.Should().Be(MemberAccessStatus.Active);
    }

    [Fact]
    public async Task A_household_keeps_a_manager_who_can_enter()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var self = (await ana.PeopleAsync(family)).Single().MemberId;
        Task<HttpResponseMessage> StepDown(string role = "Adult") =>
            ana.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{self}", new UpdateMemberRequest("Ana", role, null, false));

        await IsAsync(StepDown(), HttpStatusCode.BadRequest);
        await IsAsync(StepDown("Child"), HttpStatusCode.BadRequest);
        var person = await ana.AddAsync(family, "Luis", manager: true);
        await IsAsync(StepDown(), HttpStatusCode.BadRequest);
        var link = await ana.InvitationAsync(family, person, Luis.Email);
        await IsAsync(StepDown(), HttpStatusCode.BadRequest);
        (await ana.PeopleAsync(family)).Single(entry => entry.MemberId == self).IsManager.Should().BeTrue();

        await IsAsync((await installation.SignInAsync(Luis)).AcceptAsync(link), HttpStatusCode.NoContent);
        await IsAsync(StepDown(), HttpStatusCode.OK);
        (await StatusAsync(ana, family, self)).Should().Be(MemberAccessStatus.Active);
        (await ana.PeopleAsync(family)).Where(entry => entry.IsManager).Select(entry => entry.MemberId).Should().Equal(person);
    }

    [Fact]
    public async Task A_pet_has_no_access()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var rex = await ana.AddAsync(family, "Rex", "Pet");

        await IsAsync(ana.InviteAsync(family, rex, "rex@example.test"), HttpStatusCode.BadRequest);

        (await StatusAsync(ana, family, rex)).Should().Be(MemberAccessStatus.NoAccess);
    }

    [Fact]
    public async Task Without_a_provider_a_pet_has_no_password_and_a_disabled_person_no_session()
    {
        var home = await Household.CreateAsync(app);
        var members = $"/api/families/{home.Id}/members";
        using var added = await home.Manager.Client.PostAsJsonAsync(members, new AddMemberRequest("Rex", "Pet"));
        var rex = (await added.Content.ReadFromJsonAsync<AddMemberResponse>())!.MemberId;

        await IsAsync(home.Manager.Client.PostAsJsonAsync($"{members}/{rex}/provision-access", new ProvisionMemberAccessRequest("rex@example.test", null)), HttpStatusCode.BadRequest);
        await IsAsync(home.Manager.Client.PostAsJsonAsync($"{members}/{rex}/link-account", new LinkMemberAccountRequest("rex", "Synthetic-1")), HttpStatusCode.BadRequest);
        await IsAsync(home.Manager.Client.PostAsJsonAsync($"{members}/invite", new InviteMemberRequest("Coco", "Pet", null, false, "coco", "Synthetic-1")), HttpStatusCode.BadRequest);

        await IsAsync(home.Manager.Client.PostAsync($"{members}/{home.Adult.MemberId}/disable-access", null), HttpStatusCode.OK);
        await IsAsync(home.Adult.Client.GetAsync(members), HttpStatusCode.Forbidden);
    }

    private static Task<HttpResponseMessage> AccessAsync(ProviderInstallation.Browser by, Guid family, Guid person, string action) =>
        by.SendAsync(HttpMethod.Post, $"/api/families/{family}/members/{person}/{action}-access");

    private static async Task<MemberAccessStatus> StatusAsync(ProviderInstallation.Browser by, Guid family, Guid person) =>
        (await by.PeopleAsync(family)).Single(entry => entry.MemberId == person).AccessStatus;

    private static async Task IsAsync(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
    }
}
