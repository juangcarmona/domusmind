using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Tasks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Tasks.Behaviours;

/// <summary>
/// A household that uses its tasks and routines only through the API of the composed application, on PostgreSQL. The tests of
/// this folder check one Structured Behaviour each, from its Given to every outcome of its Then, and their files cite it from a sidecar.
/// </summary>
internal sealed class TasksHousehold(Household home, ComposedApp app)
{
    public Household Home { get; } = home;
    public HttpClient Client => Home.Manager.Client;

    public static async Task<TasksHousehold> CreateAsync(ComposedApp app) => new(await Household.CreateAsync(app), app);

    public Task<HttpResponseMessage> SendTaskAsync(string title = "Pay the electricity bill", DateOnly? due = null, Guid? assignee = null) =>
        Client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(title, Home.Id, null, Iso(due), null, null, null, assignee));

    public async Task<Guid> CreateTaskAsync(string title = "Pay the electricity bill", DateOnly? due = null, Guid? assignee = null) =>
        (await ReadAsync<CreateTaskResponse>(SendTaskAsync(title, due, assignee))).TaskId;

    public Task<HttpResponseMessage> AssignAsync(Guid task, Guid member) =>
        Client.PostAsJsonAsync($"/api/tasks/{task}/assign", new AssignTaskRequest(member));

    public Task<HttpResponseMessage> ReassignAsync(Guid task, Guid member) =>
        Client.PostAsJsonAsync($"/api/tasks/{task}/reassign", new ReassignTaskRequest(member));

    public Task<HttpResponseMessage> RescheduleAsync(Guid task, DateOnly due, string? title = null, string? color = null, TaskDetails? details = null) =>
        Client.PostAsJsonAsync($"/api/tasks/{task}/reschedule", new RescheduleTaskRequest(Iso(due), null, title, color, details));

    public Task<HttpResponseMessage> UnassignAsync(Guid task) => Client.PostAsync($"/api/tasks/{task}/unassign", null);

    public async Task<Guid> CreateAreaAsync(string name) => (await ReadAsync<JsonElement>(Client.PostAsJsonAsync("/api/responsibility-domains",
        new { familyId = Home.Id, name, color = "#A9BCF5" }))).GetProperty("responsibilityDomainId").GetGuid();

    public Task<HttpResponseMessage> CompleteAsync(Guid task) => Client.PostAsync($"/api/tasks/{task}/complete", null);

    public Task<HttpResponseMessage> CancelAsync(Guid task) => Client.PostAsync($"/api/tasks/{task}/cancel", null);

    /// <summary>The tasks of the household, whatever their state and date.</summary>
    public async Task<IReadOnlyList<EnrichedTimelineEntry>> TasksAsync() =>
        [.. (await Client.GetFromJsonAsync<EnrichedTimelineResponse>($"/api/families/{Home.Id}/timeline/enriched?types=Task"))!
            .Groups.SelectMany(group => group.Entries)];

    public async Task<EnrichedTimelineEntry> TaskAsync(Guid task) => (await TasksAsync()).Single(entry => entry.EntryId == task);

    public static CreateRoutineRequest Weekly(Guid household, params DayOfWeek[] days) =>
        new("Take the bins out", household, "Household", "#A9BCF5", "Weekly", days, [], null, null, null, [], null);

    public Task<HttpResponseMessage> SendRoutineAsync(CreateRoutineRequest routine) => Client.PostAsJsonAsync("/api/routines", routine);

    public async Task<Guid> CreateRoutineAsync(params DayOfWeek[] days) =>
        (await ReadAsync<CreateRoutineResponse>(SendRoutineAsync(Weekly(Home.Id, days)))).RoutineId;

    public Task<HttpResponseMessage> UpdateRoutineAsync(Guid routine, UpdateRoutineRequest changes) =>
        Client.PutAsJsonAsync($"/api/routines/{routine}", changes);

    public Task<HttpResponseMessage> PauseAsync(Guid routine, DateOnly? until = null) =>
        until is null ? Client.PostAsync($"/api/routines/{routine}/pause", null)
            : Client.PostAsJsonAsync($"/api/routines/{routine}/pause", new PauseRoutineRequest(until));

    public Task<HttpResponseMessage> ResumeAsync(Guid routine) => Client.PostAsync($"/api/routines/{routine}/resume", null);

    public Task<HttpResponseMessage> DeleteRoutineAsync(Guid routine) => Client.DeleteAsync($"/api/routines/{routine}");

    public async Task<IReadOnlyCollection<RoutineListItem>> RoutinesAsync() =>
        (await Client.GetFromJsonAsync<RoutineListResponse>($"/api/routines?familyId={Home.Id}"))!.Routines;

    /// <summary>The days of the seven that start on the given one on which the Agenda shows the task or the routine, for the household or for a person.</summary>
    public async Task<DateOnly[]> AgendaDaysAsync(Guid entry, DateOnly from)
    {
        var week = (await Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{Home.Id}/weekly-grid?weekStart={Iso(from)}"))!;
        return [.. week.SharedCells.Concat(week.Members.SelectMany(member => member.Cells))
            .Where(cell => cell.Tasks.Any(task => task.TaskId == entry) || cell.Routines.Any(routine => routine.RoutineId == entry))
            .Select(cell => DateOnly.Parse(cell.Date)).Distinct().Order()];
    }

    /// <summary>A routine as the Agenda shows it on a day.</summary>
    public async Task<DomusMind.Contracts.Family.WeeklyGridRoutineItem> RoutineEntryAsync(Guid routine, DateOnly day)
    {
        var week = (await Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{Home.Id}/weekly-grid?weekStart={Iso(day)}"))!;
        return week.SharedCells.Concat(week.Members.SelectMany(member => member.Cells)).Where(cell => cell.Date == Iso(day))
            .SelectMany(cell => cell.Routines).First(entry => entry.RoutineId == routine);
    }

    /// <summary>Leaves a routine as it would be after some days: every date that it holds is that much older.</summary>
    public async Task DaysPassAsync(Guid routine, int days)
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<TasksDbContext>().Database.ExecuteSqlAsync($"""
            UPDATE tasks.routines SET schedule_reminder = CASE WHEN schedule_reminder->>'OwnTimeDate' IS NOT NULL
                THEN schedule_reminder || jsonb_build_object('OwnTimeDate', (schedule_reminder->>'OwnTimeDate')::date - {days})
                ELSE schedule_reminder END, schedule_end_date = schedule_end_date - {days}, shown_from = shown_from - {days}, paused_until = paused_until - {days},
                occurrence_exceptions = (
                    SELECT coalesce(jsonb_agg(item || jsonb_build_object(
                        'OriginalDate', (item->>'OriginalDate')::date - {days},
                        'ReplacementDate', (item->>'ReplacementDate')::date - {days}) ORDER BY position), '[]')
                    FROM jsonb_array_elements(occurrence_exceptions) WITH ORDINALITY AS changes(item, position)),
                past_periods = (
                SELECT coalesce(jsonb_agg(period || jsonb_build_object(
                    'EndDate', (period->>'EndDate')::date - {days},
                    'From', (period->>'From')::date - {days}, 'Until', (period->>'Until')::date - {days}) ORDER BY position), '[]')
                FROM jsonb_array_elements(past_periods) WITH ORDINALITY AS periods(period, position))
            WHERE id = {routine}
            """);
    }

    public static async Task<T> ReadAsync<T>(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static async Task SucceedsAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    public static async Task IsRefusedAsync(Task<HttpResponseMessage> request, HttpStatusCode reason)
    {
        using var response = await request;
        response.StatusCode.Should().Be(reason, await response.Content.ReadAsStringAsync());
    }

    private static string? Iso(DateOnly? day) => day?.ToString("yyyy-MM-dd");
}
