using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;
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

    private static async Task<JsonElement> SendAsync(
        AgentApiHost host, Guid person, string text, Guid? conversationId = null, string? key = null, string? agent = null)
    {
        using var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", person, new { text, conversationId, agent });
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        using var reply = await host.Client.SendAsync(request);
        reply.StatusCode.Should().Be(HttpStatusCode.Accepted);
        return await reply.Content.ReadFromJsonAsync<JsonElement>();
    }
}
