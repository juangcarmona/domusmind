using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;

namespace DomusMind.Api.Tests.Platform;

public sealed class AgentConversationTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task An_adult_can_reopen_ordered_turns_and_other_accounts_cannot_read_or_append_to_them()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var first = await SendAsync(host, AgentApiHost.Brian, "First private question", key: "first-chat-turn");
        var firstId = first.GetProperty("id").GetGuid();
        var conversation = first.GetProperty("conversationId").GetGuid();
        var repeat = await SendAsync(host, AgentApiHost.Brian, "First private question", key: "first-chat-turn");
        repeat.GetProperty("conversationId").GetGuid().Should().Be(conversation);
        repeat.GetProperty("id").GetGuid().Should().Be(firstId);

        var claimed = (await host.ClaimAsync())!;
        using var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, $"/api/agent/work/{firstId}/complete",
            claimed.WorkToken, new CompleteWorkRequest("A private answer")));
        completed.StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await SendAsync(host, AgentApiHost.Brian, "Second private question", conversation, agent: "beaver");

        var followUpClaim = (await host.ClaimAsync())!;
        using var input = JsonDocument.Parse(followUpClaim.Item.Input);
        input.RootElement.GetProperty("text").GetString().Should().Be("Second private question");
        input.RootElement.GetProperty("earlierQuestions").EnumerateArray().Select(value => value.GetString())
            .Should().Equal("First private question");
        followUpClaim.Item.Input.Should().NotContain("A private answer").And.NotContain(conversation.ToString());

        using var list = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agent-conversations", AgentApiHost.Brian));
        list.StatusCode.Should().Be(HttpStatusCode.OK);
        list.Headers.CacheControl!.NoStore.Should().BeTrue();
        var summaries = await list.Content.ReadFromJsonAsync<JsonElement>();
        var item = summaries.EnumerateArray().Should().ContainSingle().Which;
        item.GetProperty("id").GetGuid().Should().Be(conversation);
        item.GetProperty("title").GetString().Should().Be("First private question");

        var path = $"/api/agent-conversations/{conversation}";
        using var reopened = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Brian));
        reopened.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await reopened.Content.ReadFromJsonAsync<JsonElement>();
        var turns = detail.GetProperty("turns").EnumerateArray().ToArray();
        turns.Select(turn => turn.GetProperty("text").GetString()).Should().Equal("First private question", "Second private question");
        turns[0].GetProperty("request").GetProperty("answer").GetString().Should().Be("A private answer");
        turns[1].GetProperty("request").GetProperty("id").GetGuid().Should().Be(second.GetProperty("id").GetGuid());
        turns[1].GetProperty("request").GetProperty("agent").GetString().Should().Be("beaver");

        using var manager = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Alice));
        manager.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var managerAppend = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Alice, new { conversationId = conversation, text = "Not my conversation" }));
        managerAppend.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var outsider = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, path, AgentApiHost.Carol));
        outsider.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_manager_reads_only_disclosed_child_turns_while_the_member_is_a_child()
    {
        var roster = new ChangingRoster();
        await using var host = await AgentApiHost.StartAsync(database,
            configureServices: services => services.AddSingleton<IHouseholdReader>(roster));
        var fromAdult = await SendAsync(host, AgentApiHost.Brian, "Kept private as an adult");
        var adultId = fromAdult.GetProperty("conversationId").GetGuid();
        roster.MemberRole = "Child";

        using var disclosure = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, "/api/agent-conversations/disclosure", AgentApiHost.Brian));
        disclosure.StatusCode.Should().Be(HttpStatusCode.OK);
        var notice = await disclosure.Content.ReadFromJsonAsync<JsonElement>();
        notice.GetProperty("text").GetString().Should().Contain("pueden leer");
        var revision = notice.GetProperty("revision").GetString();
        using var notYetDisclosed = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Brian, new { text = "Missing the notice" }));
        notYetDisclosed.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var childCannotReopenAdult = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Brian, new { text = "Do not change the audience", conversationId = adultId, childDisclosureRevision = revision }));
        childCannotReopenAdult.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var childTurn = await SendAsync(host, AgentApiHost.Brian, "Disclosed child conversation", childDisclosureRevision: revision);
        var childThread = childTurn.GetProperty("conversationId").GetGuid();
        var listPath = $"/api/agent-conversations?childId={roster.ChildMember}";
        using var managerList = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, listPath, AgentApiHost.Alice));
        managerList.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await managerList.Content.ReadFromJsonAsync<JsonElement>();
        list.EnumerateArray().Should().ContainSingle().Which.GetProperty("id").GetGuid().Should().Be(childThread);
        using var oldAdult = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            $"/api/agent-conversations/{adultId}?childId={roster.ChildMember}", AgentApiHost.Alice));
        oldAdult.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var childDetail = $"/api/agent-conversations/{childThread}?childId={roster.ChildMember}";
        using var managerRead = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, childDetail, AgentApiHost.Alice));
        managerRead.StatusCode.Should().Be(HttpStatusCode.OK);
        using var managerWrite = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests",
            AgentApiHost.Alice, new { text = "Wrong owner", conversationId = childThread }));
        managerWrite.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var outsider = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, childDetail, AgentApiHost.Carol));
        outsider.StatusCode.Should().Be(HttpStatusCode.NotFound);

        roster.MemberRole = "Adult";
        using var afterRoleChange = await host.Client.SendAsync(host.AsMember(HttpMethod.Get, childDetail, AgentApiHost.Alice));
        afterRoleChange.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed class ChangingRoster : IHouseholdReader
    {
        private readonly Guid managerMember = Guid.NewGuid();
        public Guid ChildMember { get; } = Guid.NewGuid();
        public string MemberRole { get; set; } = "Adult";

        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>(familyId == AgentApiHost.Household
                ? [new(managerMember, "Manager", "Manager", AgentApiHost.Alice, "Adult", true),
                    new(ChildMember, "Member", "Member", AgentApiHost.Brian, MemberRole, false)] : null);
        public async Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct) =>
            (await GetMembersAsync(familyId, ct))?.SingleOrDefault(member => member.AuthUserId == userId);
        public async Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            (await GetMembersAsync(familyId, ct))?.SingleOrDefault(member => member.Id == memberId);
        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) =>
            FindMemberAsync(AgentApiHost.Household, memberId, ct);
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) =>
            FindMemberByAccountAsync(AgentApiHost.Household, userId, ct);
        public async Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            await FindMemberAsync(familyId, memberId, ct) is not null;
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<HouseholdSettings?>(new HouseholdSettings(null, null, "es", null));
    }

    private static async Task<JsonElement> SendAsync(
        AgentApiHost host, Guid person, string text, Guid? conversationId = null, string? key = null, string? agent = null, string? childDisclosureRevision = null)
    {
        using var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", person, new { text, conversationId, agent, childDisclosureRevision });
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        using var reply = await host.Client.SendAsync(request);
        reply.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }
}
