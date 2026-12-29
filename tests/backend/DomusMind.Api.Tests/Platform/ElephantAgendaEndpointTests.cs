using System.Net;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Controllers;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed class ElephantAgendaEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly DateOnly Day = new(2027, 1, 18);
    private const string Path = "/api/agent/agenda/read";

    [Theory]
    [InlineData("owl")]
    [InlineData("elephant")]
    public async Task The_selected_agent_reads_the_day_including_member_routines_and_tasks(string agent)
    {
        await using var host = await StartAsync("America/New_York");
        var requested = agent == "owl" ? Day.AddDays(7) : Day;
        host.Clock!.SetUtcNow(new DateTimeOffset(requested.AddDays(1).ToDateTime(new TimeOnly(3, 0)), TimeSpan.Zero));
        var primary = await AddPlansAsync(host, requested);
        var claim = await ClaimAsync(host, agent);

        claim.AllowedTools.Should().Contain(ToolNames.ReadAgenda);
        claim.Item.Agent.Should().Be(agent);
        var response = await ReadAsync(host, claim, "today");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var result = (await response.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!;
        result.Day.Should().Be(requested);
        result.Plans.Should().ContainSingle().Which.Should().BeEquivalentTo(new AgendaPlanToolItem(primary, "Shared appointment", requested, null, null, null));
        result.Entries.Should().Contain(x => x.Kind == "routine" && x.Title == "Swimming" && x.People.SequenceEqual(new[] { "Brian" }));
        result.Entries.Should().Contain(x => x.Kind == "task" && x.Title == "Pack fruit" && x.Time == new TimeOnly(8, 15));
        result.Entries.Should().NotContain(x => x.Title == "Tuesday only");
        result.Truncated.Should().BeFalse();
    }

    [Fact]
    public async Task Unauthorized_callers_and_out_of_contract_selectors_cannot_read_the_agenda()
    {
        await using var host = await StartAsync();
        (await host.Client.GetAsync(Path + "?day=today")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Carol,
            new { text = "Read the Agenda", agent = "elephant" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var elephant = await ClaimAsync(host, "elephant");
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Get,
            $"{Path}?day=today&familyId={AgentApiHost.OtherHousehold}", elephant.WorkToken)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(host.WithBearer(HttpMethod.Get, Path + "?day=today&day=tomorrow", elephant.WorkToken)))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Get, Path + "?day=today", AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ReadAsync(host, elephant, "next Friday")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var relative = await ReadAsync(host, elephant, "today");
        relative.StatusCode.Should().Be(HttpStatusCode.OK);
        (await relative.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!.Day.Should().BeNull("the fixture has no household time zone");
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, $"/api/agent-requests/{elephant.Item.Id}/cancel", AgentApiHost.Alice)))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ReadAsync(host, elephant, "2027-01-18")).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    private Task<AgentApiHost> StartAsync(string? timeZone = null) => AgentApiHost.StartAsync(database,
        fakeClock: timeZone is not null,
        settings: new Dictionary<string, string?> { ["Tests:HouseholdTimeZone"] = timeZone, ["Tests:AgendaFixture"] = "true" },
        configureServices: services => services.AddControllers().AddApplicationPart(typeof(AgentAgendaController).Assembly),
        configureApp: async app =>
        {
            app.MapControllers();
            await using var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
            await core.Database.MigrateAsync();
            await CalendarModule.MigrateCalendarAsync(app.Services, CancellationToken.None);
        });

    private static async Task<Guid> AddPlansAsync(AgentApiHost host, DateOnly day)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var calendar = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        var primary = Plan(AgentApiHost.Household, "Shared appointment", day);
        var cancelled = Plan(AgentApiHost.Household, "Cancelled appointment", day);
        cancelled.Cancel();
        calendar.CalendarEvents.AddRange(primary, cancelled,
            Plan(AgentApiHost.OtherHousehold, "Other household appointment", day),
            Plan(AgentApiHost.Household, "Tomorrow's appointment", day.AddDays(1)));
        await calendar.SaveChangesAsync();
        return primary.Id.Value;
    }

    private static CalendarEvent Plan(Guid family, string title, DateOnly day) => CalendarEvent.Create(
        CalendarEventId.New(), FamilyId.From(family), EventTitle.Create(title), "Internal description",
        EventTime.Day(day), HexColor.From("#3B82F6"), DateTime.UtcNow);

    private static async Task<ClaimWorkResponse> ClaimAsync(AgentApiHost host, string agent)
    {
        var request = host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Alice,
            new { text = "Read the Agenda", agent });
        (await host.Client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        return (await host.ClaimAsync())!;
    }

    private static Task<HttpResponseMessage> ReadAsync(AgentApiHost host, ClaimWorkResponse claim, string day) =>
        host.Client.SendAsync(host.WithBearer(HttpMethod.Get, $"{Path}?day={Uri.EscapeDataString(day)}", claim.WorkToken));
}
