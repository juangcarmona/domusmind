using System.Net;
using System.Net.Http.Json;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed class RecurringAssignmentPreviewTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Route = "/api/agents/assignments/preview";
    private const string Prompt = "List our Agenda by person. Add a short joke.";
    private static readonly RecurringAssignmentPreviewRequest Proposed = new("owl", Prompt, "Europe/Madrid",
        [new([DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday], "08:00"),
            new([DayOfWeek.Saturday, DayOfWeek.Sunday], "10:30")],
        ["agenda"], "telegram-family-group");

    [Fact]
    public async Task A_manager_reviews_the_prompt_schedule_and_audience_without_starting_work()
    {
        var group = new Group();
        await using var host = await StartAsync(group);
        var january = new DateTimeOffset(host.Clock!.GetUtcNow().Year + 1, 1, 1, 5, 0, 0, TimeSpan.Zero);
        var friday = january.AddDays(((int)DayOfWeek.Friday - (int)january.DayOfWeek + 7) % 7);
        host.Clock.SetUtcNow(friday);
        using var response = await SendAsync(host, AgentApiHost.Alice, Proposed);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var review = (await response.Content.ReadFromJsonAsync<RecurringAssignmentPreview>())!;
        review.Agent.Should().Be("owl");
        review.Prompt.Should().Be(Prompt);
        review.TimeZoneId.Should().Be("Europe/Madrid");
        review.Conversation.Should().Be("Verified fixture group");
        review.Recipients.Should().Equal("Fixture one", "Fixture two");
        review.Sources.Should().Equal("agenda");
        review.Next.Take(3).Select(slot => slot.DueAt).Should().Equal(
            friday.AddHours(2), friday.AddDays(1).AddHours(4.5), friday.AddDays(2).AddHours(4.5));
        (await TriggerTestSupport.CountAsync(database, "SELECT count(*) FROM platform.work_triggers")).Should().Be(0);
        (await TriggerTestSupport.CountAsync(database, "SELECT count(*) FROM platform.work_items")).Should().Be(0);
    }

    [Fact]
    public async Task The_review_refuses_a_non_manager_an_ambiguous_schedule_and_an_unverified_group()
    {
        var group = new Group();
        await using var host = await StartAsync(group);

        using var member = await SendAsync(host, AgentApiHost.Brian, Proposed);
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var outsider = await SendAsync(host, AgentApiHost.Carol, Proposed);
        outsider.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var ambiguous = await SendAsync(host, AgentApiHost.Alice,
            Proposed with { Schedule = [.. Proposed.Schedule, new([DayOfWeek.Monday], "12:00")] });
        ambiguous.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        group.Reviews.Should().Be(0);

        group.Verified = false;
        using var unverified = await SendAsync(host, AgentApiHost.Alice, Proposed);
        unverified.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await TriggerTestSupport.CountAsync(database, "SELECT count(*) FROM platform.work_triggers")).Should().Be(0);
        (await TriggerTestSupport.CountAsync(database, "SELECT count(*) FROM platform.work_items")).Should().Be(0);
    }

    private Task<AgentApiHost> StartAsync(Group group) =>
        AgentApiHost.StartAsync(database, fakeClock: true,
            configureServices: services => services.AddSingleton<IRecurringAgendaAudience>(group));

    private static Task<HttpResponseMessage> SendAsync(AgentApiHost host, Guid actor, RecurringAssignmentPreviewRequest input) =>
        host.Client.SendAsync(host.AsMember(HttpMethod.Post, Route, actor, input));

    private sealed class Group : IRecurringAgendaAudience
    {
        public int Reviews { get; private set; }
        public bool Verified { get; set; } = true;

        public Task<ReviewedAssignmentAudience?> ReviewAsync(Guid household, Guid requester, CancellationToken cancellationToken)
        {
            Reviews++;
            household.Should().Be(AgentApiHost.Household);
            requester.Should().Be(AgentApiHost.Alice);
            return Task.FromResult<ReviewedAssignmentAudience?>(Verified ? new("Verified fixture group", ["Fixture one", "Fixture two"]) : null);
        }
    }
}
