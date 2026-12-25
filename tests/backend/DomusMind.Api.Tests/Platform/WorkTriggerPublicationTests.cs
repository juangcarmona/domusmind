using System.Net;
using System.Text.Json;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// A result is a draft until a person publishes it, under a publication grant that is separate from reading and running; a
/// publication is claimed before it is sent, sent at most once, and checked when its outcome is uncertain (BR-TRIGGER-IS-NOT-PUBLICATION).
/// </summary>
public sealed class WorkTriggerPublicationTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);

    /// <summary>A completed summary ready to publish, with the publication grant only when asked for.</summary>
    private async Task<(AgentApiHost Host, FakeSink Sink, Guid Trigger, Guid Occurrence)> ReadyDraftAsync(bool publicationGrant)
    {
        var sink = new FakeSink();
        var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning, configure: s => s.AddSingleton<IPublicationSink>(sink));
        var id = await host.ReadyTriggerAsync(Alice);
        if (publicationGrant) await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { publication = true });
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();
        await host.AnswerNextAsync("The dentist visit moved to Monday.");
        await host.TickAsync();
        var occurrence = (await host.OccurrencesAsync(Alice, id)).Single();
        occurrence.GetProperty("status").GetString().Should().Be("completed");
        return (host, sink, id, occurrence.GetProperty("id").GetGuid());
    }

    private static string Publish(Guid occurrence) => $"/api/platform/triggers/occurrences/{occurrence}/publish";

    private static async Task<JsonElement> StateAsync(AgentApiHost host, Guid trigger) =>
        (await host.OccurrencesAsync(Alice, trigger)).First(o => o.GetProperty("localDate").GetString() == "2027-01-15");

    [Fact]
    public async Task A_draft_is_never_published_by_itself_even_with_the_publication_grant()
    {
        var (host, sink, id, _) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;

        await host.TickAsync();
        host.Clock!.SetUtcNow(host.Clock.GetUtcNow().AddDays(1));
        await host.TickAsync();

        sink.Sends.Should().Be(0);
        (await StateAsync(host, id)).GetProperty("delivery").GetString().Should().Be("none");
    }

    [Fact]
    public async Task Without_the_publication_grant_publishing_is_refused_and_nothing_is_sent()
    {
        var (host, sink, id, occurrence) = await ReadyDraftAsync(publicationGrant: false);
        await using var _h = host;

        var response = await host.PostAsync(Publish(occurrence), Alice);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        sink.Sends.Should().Be(0);
        (await StateAsync(host, id)).GetProperty("delivery").GetString().Should().Be("none");
    }

    [Fact]
    public async Task A_person_publishes_the_draft_once_and_repeating_it_sends_nothing_more()
    {
        var (host, sink, id, occurrence) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;

        var first = await host.PostAsync(Publish(occurrence), Alice);
        var again = await host.PostAsync(Publish(occurrence), Alice);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        again.StatusCode.Should().Be(HttpStatusCode.OK);
        sink.Sends.Should().Be(1);
        sink.LastText.Should().Be("The dentist visit moved to Monday.");
        (await StateAsync(host, id)).GetProperty("delivery").GetString().Should().Be("delivered");
    }

    [Fact]
    public async Task Several_publish_requests_at_once_send_one_message()
    {
        var (host, sink, _, occurrence) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => host.PostAsync(Publish(occurrence), Alice)));

        sink.Sends.Should().Be(1);
    }

    [Fact]
    public async Task An_uncertain_delivery_is_checked_before_any_new_send()
    {
        var (host, sink, id, occurrence) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;
        sink.Next = new DeliveryReport(DeliveryOutcome.Uncertain, "timeout");
        await host.PostAsync(Publish(occurrence), Alice);
        (await StateAsync(host, id)).GetProperty("delivery").GetString().Should().Be("uncertain");
        var attention = await host.SendAsync(HttpMethod.Get, "/api/platform/triggers/occurrences/needs-attention", Alice);
        attention.EnumerateArray().Should().ContainSingle();

        sink.Check = DeliveryCheck.Unknown;
        var cannotTell = await host.PostAsync(Publish(occurrence), Alice);
        sink.Sends.Should().Be(1);
        cannotTell.StatusCode.Should().Be(HttpStatusCode.Conflict);

        sink.Check = DeliveryCheck.Delivered;
        var found = await host.PostAsync(Publish(occurrence), Alice);
        found.StatusCode.Should().Be(HttpStatusCode.OK);
        sink.Sends.Should().Be(1);
        (await StateAsync(host, id)).GetProperty("delivery").GetString().Should().Be("delivered");
    }

    [Fact]
    public async Task A_delivery_confirmed_as_not_sent_may_be_sent_again_and_a_definite_failure_too()
    {
        var (host, sink, id, occurrence) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;
        sink.Next = new DeliveryReport(DeliveryOutcome.Uncertain, "timeout");
        await host.PostAsync(Publish(occurrence), Alice);
        sink.Check = DeliveryCheck.NotDelivered;
        sink.Next = new DeliveryReport(DeliveryOutcome.Failed, "no_channel");

        await host.PostAsync(Publish(occurrence), Alice);

        sink.Sends.Should().Be(2);
        var state = await StateAsync(host, id);
        state.GetProperty("delivery").GetString().Should().Be("failed");
        state.GetProperty("deliveryCause").GetString().Should().Be("no_channel");

        sink.Next = new DeliveryReport(DeliveryOutcome.Delivered);
        (await host.PostAsync(Publish(occurrence), Alice)).StatusCode.Should().Be(HttpStatusCode.OK);
        sink.Sends.Should().Be(3);
    }

    [Fact]
    public async Task A_claim_that_never_reported_an_outcome_becomes_uncertain_and_is_not_resent()
    {
        var (host, sink, id, occurrence) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;
        await CountAsync(database, $"""
            WITH u AS (UPDATE platform.trigger_occurrences SET delivery = 'claimed', updated_at = now() - interval '1 day' WHERE id = '{occurrence}' RETURNING 1)
            SELECT count(*) FROM u
            """);

        host.Clock!.SetUtcNow(Morning.AddDays(5));
        await host.TickAsync();

        (await StateAsync(host, id)).GetProperty("delivery").GetString().Should().Be("uncertain");
        (await host.PostAsync(Publish(occurrence), Alice)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        sink.Sends.Should().Be(0);
    }

    [Fact]
    public async Task Only_a_completed_summary_of_the_own_household_can_be_published()
    {
        var (host, sink, _, occurrence) = await ReadyDraftAsync(publicationGrant: true);
        await using var _h = host;
        await host.PostAsync($"/api/platform/triggers/{(await host.SendAsync(HttpMethod.Get, "/api/platform/triggers", Alice)).EnumerateArray().Single().GetProperty("id").GetGuid()}/runs", Alice);

        var foreign = await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, Publish(occurrence), AgentApiHost.Carol));
        var unknown = await host.PostAsync(Publish(Guid.NewGuid()), Alice);

        foreign.StatusCode.Should().Be(HttpStatusCode.NotFound);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        sink.Sends.Should().Be(0);
    }
}
