using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Api.Tests.Tasks.Behaviours;
using DomusMind.Contracts.Family;
using FluentAssertions;

namespace DomusMind.Api.Tests.Family.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class DepartureBehaviours(ComposedApp app)
{
    [Fact]
    public async Task Cancelling_the_third_prompt_keeps_access_and_invalidates_the_sequence()
    {
        var home = await Household.CreateAsync(app);
        var client = home.Adult.Client;
        var path = $"/api/families/{home.Id}/leave";
        var first = await StartAsync(client, path);
        await ConfirmAsync(client, path, first, 3, HttpStatusCode.BadRequest);
        await ConfirmAsync(home.Child.Client, path, first, 1, HttpStatusCode.BadRequest);
        var second = await ConfirmAsync(client, path, first, 1);
        await ConfirmAsync(client, path, first, 1, HttpStatusCode.BadRequest);
        var third = await ConfirmAsync(client, path, second, 2);
        (await client.DeleteAsync(path)).EnsureSuccessStatusCode();
        await ConfirmAsync(client, path, third, 3, HttpStatusCode.BadRequest);
        (await client.GetAsync($"/api/families/{home.Id}/members")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Leaving_keeps_tasks_and_private_history_but_ends_access()
    {
        var tasks = await TasksHousehold.CreateAsync(app);
        var home = tasks.Home;
        var client = home.Adult.Client;
        var path = $"/api/families/{home.Id}/leave";
        var pending = await tasks.CreateTaskAsync("Water the plants", assignee: home.Adult.MemberId);
        var done = await tasks.CreateTaskAsync("Feed the cat", assignee: home.Adult.MemberId);
        (await client.PostAsync($"/api/tasks/{done}/complete", null)).EnsureSuccessStatusCode();
        var history = await client.PostAsJsonAsync("/api/agent-requests", new { text = "Private question", agent = "owl" });
        var thread = (await history.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("conversationId").GetGuid();
        var conversation = $"/api/agent-conversations/{thread}";

        var first = await StartAsync(client, path);
        var second = await ConfirmAsync(client, path, first, 1);
        var third = await ConfirmAsync(client, path, second, 2);
        (await client.GetAsync(conversation)).EnsureSuccessStatusCode();
        await ConfirmAsync(client, path, third, 3, HttpStatusCode.NoContent);

        (await client.GetAsync(conversation)).IsSuccessStatusCode.Should().BeFalse();
        (await home.Manager.Client.GetAsync(conversation)).IsSuccessStatusCode.Should().BeFalse();
        (await tasks.TaskAsync(pending)).AssigneeId.Should().Be(home.Adult.MemberId);
        (await tasks.TaskAsync(done)).Status.Should().Be("Completed");
        (await tasks.TaskAsync(done)).AssigneeId.Should().Be(home.Adult.MemberId);
        var members = $"/api/families/{home.Id}/members";
        var person = (await home.Manager.Client.GetFromJsonAsync<MemberDirectoryItemResponse[]>(members))!
            .Single(p => p.MemberId == home.Adult.MemberId);
        person.Name.Should().Be("Marta");
        person.AccessStatus.Should().Be(MemberAccessStatus.Disabled);
        (await home.Manager.Client.PostAsync($"{members}/{person.MemberId}/enable-access", null)).EnsureSuccessStatusCode();
        (await client.GetStringAsync(conversation)).Should().Contain("Private question");
    }

    [Fact]
    public async Task Departure_ends_all_provider_sessions_even_after_access_is_enabled_again()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var mira = new ProviderAccount("mira", "mira@example.test");
        var person = await ana.AddAsync(family, "Mira");
        var browser = await installation.SignInAsync(mira);
        (await browser.AcceptAsync(await ana.InvitationAsync(family, person, mira.Email))).EnsureSuccessStatusCode();
        var other = await installation.SignInAsync(mira);
        var path = $"/api/families/{family}/leave";
        var token = await (await browser.SendAsync(HttpMethod.Post, path)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Guid>();
        for (var step = 1; step <= 3; step++)
        {
            using var response = await browser.SendAsync(HttpMethod.Put, path, new { token, step });
            if (step < 3)
                token = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Guid>();
            else
                response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        (await other.GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ana.SendAsync(HttpMethod.Post, $"/api/families/{family}/members/{person}/enable-access")).EnsureSuccessStatusCode();
        (await browser.GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await other.GetAsync("/api/families/mine")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await (await installation.SignInAsync(mira)).PeopleAsync(family)).Single(m => m.IsCurrentUser).MemberId.Should().Be(person);
    }

    [Fact]
    public async Task A_manager_must_resign_first()
    {
        var home = await Household.CreateAsync(app);
        var path = $"/api/families/{home.Id}/leave";
        (await home.Manager.Client.PostAsync(path, null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static async Task<Guid> StartAsync(HttpClient client, string path) =>
        await (await client.PostAsync(path, null)).EnsureSuccessStatusCode().Content.ReadFromJsonAsync<Guid>();

    private static async Task<Guid> ConfirmAsync(HttpClient client, string path, Guid token, int step,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.PutAsJsonAsync(path, new { token, step });
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
        return expected == HttpStatusCode.OK ? await response.Content.ReadFromJsonAsync<Guid>() : Guid.Empty;
    }
}
