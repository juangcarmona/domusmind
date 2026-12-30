using System.Net;
using DomusMind.Api.Tests.Platform;
using DomusMind.Modules.Knowledge.Contracts;
using FluentAssertions;
using FluentAssertions.Execution;

namespace DomusMind.Api.Tests.Knowledge;

public sealed partial class KnowledgeMemoryEndpointTests
{
    [Fact]
    public async Task A_skill_proposal_claim_cannot_read_or_write_memory_or_handoffs()
    {
        await using var host = await StartAsync();
        var normal = await NewSessionAsync(host, AgentApiHost.Alice, "Compare synthetic quotes.");
        var entry = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, normal,
            Record(MemoryTypes.Result, MemoryActors.Household, "Synthetic proposal."))));

        using var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice,
            new { text = "Shorten the sample answers.", agent = "owl", skillImprovement = true });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        var claim = (await host.ClaimAsync())!;
        var skill = new Session(claim.WorkToken, MemoryActors.Session(claim.Item.Id));
        var handoff = Guid.NewGuid();

        using var assertions = new AssertionScope();
        foreach (var call in new[]
        {
            Agent(host, HttpMethod.Get, AgentMemory, skill),
            Agent(host, HttpMethod.Get, $"{AgentMemory}/{entry.Id}", skill),
            Agent(host, HttpMethod.Post, AgentMemory, skill, Record(MemoryTypes.Result, MemoryActors.Household, "Synthetic text.")),
            Agent(host, HttpMethod.Put, $"{AgentMemory}/{entry.Id}", skill, new EditMemoryRequest("Synthetic edit.")),
            Agent(host, HttpMethod.Delete, $"{AgentMemory}/{entry.Id}", skill),
            Agent(host, HttpMethod.Get, $"{AgentHandoffs}/{handoff}", skill),
            Agent(host, HttpMethod.Post, AgentHandoffs, skill, new SealHandoffRequest(normal.Actor, "Continue.", [entry.Id])),
            Agent(host, HttpMethod.Put, $"{AgentHandoffs}/{handoff}", skill, new CorrectHandoffRequest("Continue.", [entry.Id])),
            Agent(host, HttpMethod.Post, $"{AgentHandoffs}/{handoff}/acknowledge", skill, new AcknowledgeHandoffRequest(1)),
        })
        {
            using (call)
            using (var response = await host.Client.SendAsync(call))
                response.StatusCode.Should().Be(HttpStatusCode.Forbidden, $"{call.Method} {call.RequestUri}");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_read_in_progress_does_not_return_memory_withdrawn_while_checking_its_source(bool list)
    {
        var source = new PausedSource();
        await using var host = await StartAsync(sourceVersions: source);
        var session = await NewSessionAsync(host, AgentApiHost.Alice, "Compare synthetic quotes.");
        var request = Record(MemoryTypes.Result, MemoryActors.Household, "Synthetic result.") with
        {
            Source = new MemorySourceRef(source.OwningModule, "synthetic-quote", "1"),
        };
        var entry = await ReadAsync<MemoryView>(await host.Client.SendAsync(Agent(host, HttpMethod.Post, AgentMemory, session, request)));
        var path = $"{WebMemory}/{entry.Id}";
        var pending = host.Client.SendAsync(host.AsMember(HttpMethod.Get, list ? WebMemory : path, AgentApiHost.Brian));

        try
        {
            await source.Started.Task.WaitAsync(TimeSpan.FromSeconds(15));
            using var withdrawal = await host.Client.SendAsync(host.AsMember(HttpMethod.Delete, path, AgentApiHost.Alice));
            withdrawal.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }
        finally
        {
            source.Continue.TrySetResult();
        }

        using var response = await pending;
        if (list)
            (await ReadAsync<List<MemoryView>>(response)).Should().NotContain(e => e.Id == entry.Id);
        else
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private sealed class PausedSource : ISourceVersions
    {
        public string OwningModule => "synthetic-quotes";
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Continue { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<string?> CurrentVersionAsync(string recordId, CancellationToken cancellationToken)
        {
            Started.TrySetResult();
            await Continue.Task.WaitAsync(cancellationToken);
            return "1";
        }
    }
}
