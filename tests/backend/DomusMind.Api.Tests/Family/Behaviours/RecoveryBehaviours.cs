using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.EntityFrameworkCore.Models;

namespace DomusMind.Api.Tests.Family.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class RecoveryBehaviours(ComposedApp app)
{
    private static readonly ProviderAccount Nora = new("nora", "nora@example.test");
    private static readonly ProviderAccount NewIdentity = new("replacement", "new@example.test");
    private const string Notices = "/api/access/recovery-notices";

    private static async Task<ProviderInstallation.Browser> Join(ProviderInstallation installation,
        ProviderInstallation.Browser manager, Guid family, Guid person, ProviderAccount account)
    {
        var browser = await installation.SignInAsync(account);
        (await browser.AcceptAsync(await manager.InvitationAsync(family, person, account.Email))).EnsureSuccessStatusCode();
        return browser;
    }

    private static Task<HttpResponseMessage> Recover(ProviderInstallation.Browser sender, Guid family, Guid person) =>
        sender.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{person}/access-invitation",
            new { email = NewIdentity.Email, recovery = true });

    private static async Task<string> Link(ProviderInstallation.Browser sender, Guid family, Guid person)
    {
        using var response = await Recover(sender, family, person);
        var result = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        return result.GetProperty("path").GetString()!["/access#".Length..];
    }

    [Theory]
    [InlineData("Adult")]
    [InlineData("Child")]
    public async Task The_person_receives_a_private_warning_on_their_existing_session(string role)
    {
        var (installation, manager, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await manager.AddAsync(family, "Nora", role);
        var old = await Join(installation, manager, family, person, Nora);
        var token = await Link(manager, family, person);
        var notice = await (await old.GetAsync(Notices)).EnsureSuccessStatusCode().Content.ReadAsStringAsync();
        notice.Should().Contain("\"isTarget\":true").And.NotContain(token).And.NotContain(NewIdentity.Email);
        (await (await manager.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain("\"isTarget\":false");
    }

    [Fact]
    public async Task Only_the_recipient_can_dismiss_a_notice_across_devices()
    {
        var (installation, manager, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await manager.AddAsync(family, "Nora");
        var old = await Join(installation, manager, family, person, Nora);
        await Link(manager, family, person);
        var notices = await (await manager.GetAsync(Notices)).Content.ReadFromJsonAsync<System.Text.Json.JsonElement[]>();
        var id = notices!.Single().GetProperty("id").GetGuid();
        var path = $"{Notices}/{id}";
        (await old.SendAsync(HttpMethod.Delete, path)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var otherDevice = await installation.SignInAsync(ProviderInstallation.Ana);
        (await (await otherDevice.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain(id.ToString());
        (await manager.SendAsync(HttpMethod.Delete, path)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await (await otherDevice.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Be("[]");
        (await (await old.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain("Nora");
        await Link(manager, family, person);
        (await (await otherDevice.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain("Nora").And.NotContain(id.ToString());
    }

    [Fact]
    public async Task A_former_adult_and_another_household_cannot_read_the_notice()
    {
        var (installation, manager, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await manager.AddAsync(family, "Nora");
        await Join(installation, manager, family, person, Nora);
        var adult = await manager.AddAsync(family, "Tess");
        var tess = await Join(installation, manager, family, adult, new("tess", "tess@example.test"));
        await Link(manager, family, person);
        (await (await tess.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain("Nora");
        (await manager.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{adult}",
            new UpdateMemberRequest("Tess", "Child", null, false))).EnsureSuccessStatusCode();
        (await (await tess.GetAsync(Notices)).EnsureSuccessStatusCode().Content.ReadAsStringAsync()).Should().Be("[]");
        using var scope = installation.Service<IServiceScopeFactory>().CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        var identity = new ProviderAccount("neighbour", "neighbour@example.test");
        db.AuthUsers.Add(new AuthUser { UserId = Guid.NewGuid(), Email = identity.Email, PasswordHash = "",
            CreatedAtUtc = DateTime.UtcNow, ExternalIssuer = "https://identity.example.test", ExternalSubject = identity.Subject });
        await db.SaveChangesAsync();
        var neighbour = await installation.SignInAsync(identity);
        var created = await neighbour.SendAsync(HttpMethod.Post, "/api/families", new CreateFamilyRequest("The Hills", "en"));
        var other = (await created.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CreateFamilyResponse>())!.FamilyId;
        (await neighbour.SendAsync(HttpMethod.Post, $"/api/families/{other}/onboarding",
            new CompleteOnboardingRequest("Ivo", null, null))).EnsureSuccessStatusCode();
        (await (await neighbour.GetAsync(Notices)).EnsureSuccessStatusCode().Content.ReadAsStringAsync()).Should().Be("[]");
    }

    [Fact]
    public async Task Recovery_notifies_other_adults_and_only_one_replacement_can_enter()
    {
        var (installation, ivo, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ivo.AddAsync(family, "Nora");
        var old = await Join(installation, ivo, family, person, Nora);
        var account = await old.AccountAsync();
        using var scope = installation.Service<IServiceScopeFactory>().CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        db.Add(new OpenIddictEntityFrameworkCoreAuthorization { Subject = account.ToString(), Status = "valid", Type = "permanent" });
        db.Add(new OpenIddictEntityFrameworkCoreToken { Subject = account.ToString(), Status = "valid", Type = "refresh_token" });
        db.RefreshTokens.Add(new RefreshTokenRecord { Id = Guid.NewGuid(), UserId = account, TokenHash = "synthetic",
            CreatedAtUtc = DateTime.UtcNow, ExpiresAtUtc = DateTime.UtcNow.AddDays(1) });
        await db.SaveChangesAsync();
        var second = await installation.SignInAsync(Nora);
        (await second.AccountAsync()).Should().Be(account);
        var tess = await Join(installation, ivo, family, await ivo.AddAsync(family, "Tess"), new("tess", "tess@example.test"));
        var child = await Join(installation, ivo, family, await ivo.AddAsync(family, "Leo", "Child"), new("leo", "leo@example.test"));
        (await Recover(tess, family, person)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Recover(ivo, family, (await ivo.PeopleAsync(family)).Single(x => x.IsCurrentUser).MemberId))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var path = $"/api/families/{family}/members/{person}/access-invitation";
        (await ivo.SendAsync(HttpMethod.Put, path, new { email = "tess@example.test", recovery = true }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ivo.InviteAsync(family, person, NewIdentity.Email)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var token = await Link(ivo, family, person);
        (await db.RefreshTokens.AsNoTracking().SingleAsync(t => t.UserId == account)).IsRevoked.Should().BeFalse();
        foreach (var adult in new[] { ivo, tess })
        {
            var notice = await (await adult.GetAsync(Notices)).EnsureSuccessStatusCode().Content.ReadAsStringAsync();
            notice.Should().Contain("Nora").And.NotContain(token).And.NotContain(NewIdentity.Email);
        }
        (await (await child.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Be("[]");
        (await (await second.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain("Nora");
        (await old.AccountAsync()).Should().Be(account);
        (await ivo.PeopleAsync(family)).Single(m => m.MemberId == person).AccessStatus.Should().Be(MemberAccessStatus.Active);

        foreach (var invalid in new[] { NewIdentity with { EmailVerified = false }, NewIdentity with { Email = "wrong@example.test" },
            NewIdentity with { Subject = Nora.Subject }, NewIdentity with { Subject = "tess" } })
            (await (await installation.SignInAsync(invalid)).AcceptAsync(token)).IsSuccessStatusCode.Should().BeFalse();

        var a = await installation.SignInAsync(NewIdentity);
        var b = await installation.SignInAsync(NewIdentity with { Subject = "other" });
        var results = await Task.WhenAll(a.AcceptAsync(token), b.AcceptAsync(token));
        results.Select(r => r.StatusCode).Should().BeEquivalentTo([HttpStatusCode.NoContent, HttpStatusCode.BadRequest]);
        (await db.RefreshTokens.AsNoTracking().SingleAsync(t => t.UserId == account)).IsRevoked.Should().BeTrue();
        (await db.Set<OpenIddictEntityFrameworkCoreAuthorization>().AsNoTracking()
            .SingleAsync(t => t.Subject == account.ToString())).Status.Should().Be("revoked");
        (await db.Set<OpenIddictEntityFrameworkCoreToken>().AsNoTracking()
            .SingleAsync(t => t.Subject == account.ToString())).Status.Should().Be("revoked");
        (await db.AuthUsers.CountAsync()).Should().Be(4);
        var winner = results[0].IsSuccessStatusCode ? a : b;
        (await winner.AccountAsync()).Should().Be(account);
        (await winner.PeopleAsync(family)).Single(m => m.IsCurrentUser).MemberId.Should().Be(person);
        foreach (var stale in new[] { old, second, await installation.SignInAsync(Nora) })
            (await stale.GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await (await installation.SignInAsync(NewIdentity with { Subject = "replay" })).AcceptAsync(token))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Only_the_operator_can_recover_the_sole_manager_without_joining_the_household()
    {
        var operatorId = Guid.NewGuid();
        await using var installation = new ProviderInstallation(await app.StartProductionAsync(operatorId));
        (await installation.SetUpAsync(ProviderInstallation.Ana.Email, ComposedApp.SetupToken)).EnsureSuccessStatusCode();
        var manager = await installation.SignInAsync(ProviderInstallation.Ana);
        var account = await manager.AccountAsync();
        var created = await manager.SendAsync(HttpMethod.Post, "/api/families", new CreateFamilyRequest("The Hills", "en"));
        var family = (await created.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CreateFamilyResponse>())!.FamilyId;
        (await manager.SendAsync(HttpMethod.Post, $"/api/families/{family}/onboarding",
            new CompleteOnboardingRequest("Oren", null, null))).EnsureSuccessStatusCode();
        var person = (await manager.PeopleAsync(family)).Single(x => x.IsCurrentUser).MemberId;
        var lia = await Join(installation, manager, family, await manager.AddAsync(family, "Lia"), new("lia", "lia@example.test"));
        var path = $"/api/platform/families/{family}/members/{person}/recovery";
        var request = new { email = NewIdentity.Email };
        (await manager.SendAsync(HttpMethod.Put, path, request)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var scope = installation.Service<IServiceScopeFactory>().CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        var identity = new ProviderAccount("operator", "operator@example.test");
        db.AuthUsers.Add(new AuthUser { UserId = operatorId, Email = identity.Email, PasswordHash = "",
            CreatedAtUtc = DateTime.UtcNow, ExternalIssuer = "https://identity.example.test", ExternalSubject = identity.Subject });
        await db.SaveChangesAsync();
        var outsider = await installation.SignInAsync(identity);
        var response = await outsider.SendAsync(HttpMethod.Put, path, request);
        var data = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var link = data.GetProperty("path").GetString()!["/access#".Length..];
        (await outsider.GetAsync($"/api/families/{family}/members")).IsSuccessStatusCode.Should().BeFalse();
        (await manager.RevokeAsync(family, person)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await (await lia.GetAsync(Notices)).Content.ReadAsStringAsync()).Should().Contain("Oren");
        var replacement = await installation.SignInAsync(NewIdentity);
        (await replacement.AcceptAsync(link)).EnsureSuccessStatusCode();
        (await replacement.AccountAsync()).Should().Be(account);
        (await replacement.PeopleAsync(family)).Single(x => x.IsCurrentUser).IsManager.Should().BeTrue();
        (await manager.GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var peer = await Join(installation, replacement, family, await replacement.AddAsync(family, "Ivo", manager: true),
            new("ivo", "ivo@example.test"));
        (await Recover(peer, family, person)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await peer.RevokeAsync(family, person)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await peer.SendAsync(HttpMethod.Post, $"/api/families/{family}/members/{person}/disable-access"))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await outsider.SendAsync(HttpMethod.Put, path, request)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_invitation_cannot_take_over_a_person_who_became_a_manager_after_issue()
    {
        var (installation, manager, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await manager.AddAsync(family, "Nora");
        var old = await Join(installation, manager, family, person, Nora);
        var token = await Link(manager, family, person);
        (await manager.SendAsync(HttpMethod.Put, $"/api/families/{family}/members/{person}",
            new UpdateMemberRequest("Nora", "Adult", null, true))).EnsureSuccessStatusCode();
        (await (await installation.SignInAsync(NewIdentity)).AcceptAsync(token)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await old.PeopleAsync(family)).Single(x => x.IsCurrentUser).IsManager.Should().BeTrue();
        (await manager.RevokeAsync(family, person)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Disabled_access_stays_disabled_until_a_live_recovery_link_is_used()
    {
        var (installation, manager, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await manager.AddAsync(family, "Nora");
        var old = await Join(installation, manager, family, person, Nora);
        var account = await old.AccountAsync();
        (await manager.SendAsync(HttpMethod.Post, $"/api/families/{family}/members/{person}/disable-access")).EnsureSuccessStatusCode();
        var first = await Link(manager, family, person);
        var replaced = await Link(manager, family, person);
        var browser = await installation.SignInAsync(NewIdentity);
        (await browser.AcceptAsync(first)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await manager.RevokeAsync(family, person)).EnsureSuccessStatusCode();
        (await browser.AcceptAsync(replaced)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var expired = await Link(manager, family, person);
        using var scope = installation.Service<IServiceScopeFactory>().CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        await db.Set<ExternalAccessInvitation>().Where(x => x.UserId == account)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAtUtc, DateTime.UtcNow.AddMinutes(-1)));
        (await browser.AcceptAsync(expired)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await (await installation.SignInAsync(Nora)).GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await browser.AcceptAsync(await Link(manager, family, person))).EnsureSuccessStatusCode();
        (await browser.AccountAsync()).Should().Be(account);
    }
}
