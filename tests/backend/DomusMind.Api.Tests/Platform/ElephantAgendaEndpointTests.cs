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
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Platform;

public sealed class ElephantAgendaEndpointTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly DateOnly Day = new(2027, 1, 18);
    private const string Path = "/api/agent/agenda/read";

    [Fact]
    public async Task The_selected_elephant_reads_only_scheduled_plans_of_the_live_requesters_household()
    {
        await using var host = await StartAsync("America/New_York");
        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 1, 19, 3, 0, 0, TimeSpan.Zero));
        var primary = await AddPlansAsync(host);
        var claim = await ClaimAsync(host, "elephant");

        claim.AllowedTools.Should().Equal(ToolNames.ReadAgenda);
        claim.Item.Agent.Should().Be("elephant");
        var response = await ReadAsync(host, claim, "today");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        var result = (await response.Content.ReadFromJsonAsync<AgendaReadToolResponse>())!;
        result.Day.Should().Be(Day);
        result.Plans.Should().ContainSingle().Which.Should().Be(new AgendaPlanToolItem(primary, "Shared appointment", Day, null, null, null));
        result.Truncated.Should().BeFalse();
    }

    [Fact]
    public async Task Unauthorized_callers_and_out_of_contract_selectors_cannot_read_the_agenda()
    {
        await using var host = await StartAsync();
        (await host.Client.GetAsync(Path + "?day=today")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Carol,
            new { text = "Read the Agenda", agent = "elephant" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var owl = await ClaimAsync(host, "owl");
        (await ReadAsync(host, owl, "today")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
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
        settings: new Dictionary<string, string?> { ["Tests:HouseholdTimeZone"] = timeZone },
        configureServices: services =>
        {
            services.AddControllers().AddApplicationPart(typeof(AgentAgendaController).Assembly);
            using var configuration = new ConfigurationManager();
            configuration["ConnectionStrings:domusmind"] = database.ConnectionString;
            services.AddCalendarPersistence(configuration);
            services.AddScoped<ICalendarPlanReader, CalendarPlanReader>();
        },
        configureApp: async app =>
        {
            app.MapControllers();
            await using var core = new DomusMindDbContext(
                new DbContextOptionsBuilder<DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
            await core.Database.MigrateAsync();
            await CalendarModule.MigrateCalendarAsync(app.Services, CancellationToken.None);
        });

    private static async Task<Guid> AddPlansAsync(AgentApiHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var calendar = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        var primary = Plan(AgentApiHost.Household, "Shared appointment", Day);
        var cancelled = Plan(AgentApiHost.Household, "Cancelled appointment", Day);
        cancelled.Cancel();
        calendar.CalendarEvents.AddRange(primary, cancelled,
            Plan(AgentApiHost.OtherHousehold, "Other household appointment", Day),
            Plan(AgentApiHost.Household, "Tomorrow's appointment", Day.AddDays(1)));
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
