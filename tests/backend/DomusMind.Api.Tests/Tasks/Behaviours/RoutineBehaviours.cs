using DomusMind.Modules.Tasks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Tasks;
using FluentAssertions;
using WeeklyGridRoutineItem = DomusMind.Contracts.Family.WeeklyGridRoutineItem;
using static DomusMind.Api.Tests.Tasks.Behaviours.TasksHousehold;

namespace DomusMind.Api.Tests.Tasks.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class RoutineBehaviours(ComposedApp app)
{
    private static readonly DateOnly Monday = Household.Day.AddDays(-2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Friday = Monday.AddDays(4);

    [Fact]
    public async Task A_stale_skip_does_not_replace_a_move()
    {
        var tasks = await CreateAsync(app);
        var original = Today.AddDays(1);
        var id = await tasks.CreateRoutineAsync(original.DayOfWeek);
        var path = $"/api/routines/{id}/occurrences/{original:yyyy-MM-dd}";
        var destination = original.AddDays(1);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(path + "/move", new { date = destination, time = "18:00" }));
        await IsRefusedAsync(tasks.Client.PutAsync(path + "/skip", null), HttpStatusCode.BadRequest);
        (await tasks.AgendaDaysAsync(id, original)).Should().Equal(destination);
        (await tasks.RoutinesAsync()).Single().SkippedDays.Should().BeEmpty();
    }

    [Fact]
    public async Task Only_an_adult_can_approve_the_moved_reminder_at_its_own_time()
    {
        var tasks = await CreateAsync(app);
        var day = Today.AddDays(1);
        var request = Weekly(tasks.Home.Id, day.DayOfWeek) with { Time = new(10, 0), Reminder = new(60) };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        var path = $"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/move";
        var move = new { date = day, time = "08:00", atItsOwnTime = true };
        await IsRefusedAsync(tasks.Home.Child.Client.PutAsJsonAsync(path, move), HttpStatusCode.Forbidden);
        await IsRefusedAsync(tasks.Client.PutAsJsonAsync(path, move with { time = "11:00" }), HttpStatusCode.BadRequest);
        (await tasks.RoutineEntryAsync(id, day)).Time.Should().Be("10:00");
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(path, move));
        (await tasks.RoutinesAsync()).Single().Reminder.Should().Be(new RoutineReminder(60, AtItsOwnTime: true, OwnTimeDate: day));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_skip_saved_without_an_end_time_key_allows_further_writes(bool undo)
    {
        var tasks = await CreateAsync(app);
        var day = Today.AddDays(1);
        var id = await tasks.CreateRoutineAsync(day.DayOfWeek);
        var skip = $"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/skip";
        await SucceedsAsync(tasks.Client.PutAsync(skip, null));
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TasksDbContext>();
        await db.Database.ExecuteSqlAsync($"""
            UPDATE tasks.routines SET occurrence_exceptions = jsonb_build_array((occurrence_exceptions->0) - 'ReplacementEndTime')
            WHERE id = {id}
            """);
        if (undo)
            await SucceedsAsync(tasks.Client.DeleteAsync(skip));
        else
            await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{day.AddDays(7):yyyy-MM-dd}/move",
                new { date = day.AddDays(8), time = "18:00" }));
        (await tasks.RoutinesAsync()).Single().SkippedDays.Should().Equal(undo ? [] : new[] { day });
    }

    [Fact]
    public async Task A_future_replacement_can_change_after_the_original_day_has_passed()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        var original = Today.AddDays(1);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{original:yyyy-MM-dd}/move",
            new { date = original.AddDays(2), time = "17:00" }));
        await tasks.DaysPassAsync(id, 2);
        original = original.AddDays(-2);
        var path = $"/api/routines/{id}/occurrences/{original:yyyy-MM-dd}/move";
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(path, new { date = Today.AddDays(1), time = "18:00" }));
        var week = await tasks.Client.GetFromJsonAsync<DomusMind.Contracts.Family.WeeklyGridResponse>(
            $"/api/families/{tasks.Home.Id}/weekly-grid?weekStart={Today:yyyy-MM-dd}");
        week!.SharedCells.SelectMany(c => c.Routines).Single(r => r.OriginalDate == original).Time.Should().Be("18:00");
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(path, new { date = Today.AddDays(2), time = "19:00" }));
        await IsRefusedAsync(tasks.Client.DeleteAsync(path), HttpStatusCode.BadRequest);
        (await tasks.AgendaDaysAsync(id, original)).Should().NotContain(original);
    }

    [Fact]
    public async Task An_approved_reminder_remains_visible_and_editable_until_the_replacement_day()
    {
        var tasks = await CreateAsync(app);
        var original = Today.AddDays(1);
        var request = Weekly(tasks.Home.Id) with { Frequency = "Daily", Time = new(8, 0), Reminder = new(At: new(7, 0)) };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{original:yyyy-MM-dd}/move",
            new { date = original.AddDays(2), time = "08:00" }));
        var edit = new UpdateRoutineRequest("Dance", "Household", "#112233", "Daily",
            [], [], null, new(8, 0), null, [], null, Reminder: new(At: new(7, 0), AtItsOwnTime: true, OwnTimeDate: original));
        await SucceedsAsync(tasks.UpdateRoutineAsync(id, edit));
        await tasks.DaysPassAsync(id, 2);
        var reminder = edit.Reminder! with { OwnTimeDate = original.AddDays(-2) };
        (await tasks.RoutinesAsync()).Single().Reminder.Should().Be(reminder);
        await SucceedsAsync(tasks.UpdateRoutineAsync(id, edit with { Name = "Dance class", Reminder = reminder }));
        (await tasks.RoutinesAsync()).Single().Reminder.Should().Be(reminder);
    }

    [Fact]
    public async Task A_child_moving_a_class_cannot_transfer_an_adults_quiet_hours_permission()
    {
        var tasks = await CreateAsync(app);
        var day = Today.AddDays(1);
        var request = Weekly(tasks.Home.Id, day.DayOfWeek) with
        {
            Time = new(8, 0), Reminder = new(60, AtItsOwnTime: true, OwnTimeDate: day)
        };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        await SucceedsAsync(tasks.Home.Child.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/move",
            new { date = day, time = "06:00" }));
        (await tasks.RoutinesAsync()).Single().Reminder!.AtItsOwnTime.Should().BeFalse();
    }

    [Fact]
    public async Task A_paused_routine_rejects_a_reminder_after_a_moved_start()
    {
        var tasks = await CreateAsync(app);
        var day = Today.AddDays(2);
        var request = Weekly(tasks.Home.Id) with { Frequency = "Daily", Time = new(17, 0), Reminder = new(At: new(14, 0)) };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/move",
            new { date = day, time = "15:00" }));
        await SucceedsAsync(tasks.PauseAsync(id));
        var edit = new UpdateRoutineRequest("Dance", "Household", "#112233", "Daily",
            [], [], null, new(17, 0), null, [], null, Reminder: new(At: new(16, 0)));
        await IsRefusedAsync(tasks.UpdateRoutineAsync(id, edit), HttpStatusCode.BadRequest);
        await SucceedsAsync(tasks.ResumeAsync(id));
        (await tasks.RoutineEntryAsync(id, day)).Time.Should().Be("15:00");
    }

    [Fact]
    public async Task A_pause_ending_before_the_new_day_keeps_the_moved_class()
    {
        var tasks = await CreateAsync(app);
        var day = Today.AddDays(2);
        var id = await tasks.CreateRoutineAsync(day.DayOfWeek);
        var destination = day.AddDays(2);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/move",
            new { date = destination, time = "18:00" }));
        await SucceedsAsync(tasks.PauseAsync(id, day.AddDays(1)));
        (await tasks.AgendaDaysAsync(id, Today)).Should().Equal(destination);
    }

    [Fact]
    public async Task A_new_regular_class_and_an_advanced_class_have_distinct_origins()
    {
        var tasks = await CreateAsync(app);
        var later = Today.AddDays(2);
        var request = Weekly(tasks.Home.Id, later.DayOfWeek) with { Time = new(17, 0) };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{later:yyyy-MM-dd}/move",
            new { date = Today, time = "17:00" }));
        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Dance", "Household", "#112233", "Weekly",
            [Today.DayOfWeek, later.DayOfWeek], [], null, new(17, 0), null, [], null)));
        var week = await tasks.Client.GetFromJsonAsync<DomusMind.Contracts.Family.WeeklyGridResponse>(
            $"/api/families/{tasks.Home.Id}/weekly-grid?weekStart={Today:yyyy-MM-dd}");
        var entries = week!.SharedCells.Single(c => c.Date == Today.ToString("yyyy-MM-dd")).Routines;
        entries.Select(r => r.OriginalDate).Should().BeEquivalentTo(new DateOnly?[] { Today, later });
        (await tasks.AgendaDaysAsync(id, Today)).Should().Equal(Today);
    }

    [Fact]
    public async Task A_move_into_a_later_pause_is_hidden()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        var tomorrow = Today.AddDays(1);
        var later = Today.AddDays(2);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{tomorrow:yyyy-MM-dd}/move",
            new { date = later, time = "18:00" }));
        await SucceedsAsync(tasks.PauseAsync(id, later.AddDays(1)));
        (await tasks.AgendaDaysAsync(id, Today)).Should().Equal(later.AddDays(1), later.AddDays(2), later.AddDays(3), later.AddDays(4));
    }

    [Fact]
    public async Task A_move_to_an_earlier_day_stays_in_history_after_a_series_edit()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        var later = Today.AddDays(3);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/routines/{id}/occurrences/{later:yyyy-MM-dd}/move",
            new { date = Today, time = "18:00" }));
        await tasks.DaysPassAsync(id, 1);
        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Reading", "Household", "#112233", "Daily",
            [], [], null, new(17, 0), null, [], null)));
        var yesterday = Today.AddDays(-1);
        var week = await tasks.Client.GetFromJsonAsync<DomusMind.Contracts.Family.WeeklyGridResponse>(
            $"/api/families/{tasks.Home.Id}/weekly-grid?weekStart={yesterday:yyyy-MM-dd}");
        var entries = week!.SharedCells.Single(c => c.Date == yesterday.ToString("yyyy-MM-dd")).Routines;
        entries.Single(r => r.Time == "18:00").Name.Should().Be("Take the bins out");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Moving_one_Thursday_to_Saturday_keeps_both_and_can_be_undone(bool forOnePerson)
    {
        var tasks = await CreateAsync(app);
        var request = Weekly(tasks.Home.Id, DayOfWeek.Thursday, DayOfWeek.Saturday) with { Time = new(17, 0) };
        if (forOnePerson)
            request = request with { Scope = "Members", TargetMemberIds = [tasks.Home.Child.MemberId] };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        var thursday = Today.AddDays(7 + (4 - (int)Today.DayOfWeek + 7) % 7);
        var saturday = thursday.AddDays(2);
        var url = $"/api/routines/{id}/occurrences/{thursday:yyyy-MM-dd}/move";
        var move = new { date = saturday, time = "18:00" };
        await IsRefusedAsync((await CreateAsync(app)).Client.PutAsJsonAsync(url, move), HttpStatusCode.Forbidden);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(url, move));
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(url, move));
        (await tasks.AgendaDaysAsync(id, thursday)).Should().Equal(saturday);
        var week = await tasks.Client.GetFromJsonAsync<DomusMind.Contracts.Family.WeeklyGridResponse>(
            $"/api/families/{tasks.Home.Id}/weekly-grid?weekStart={thursday:yyyy-MM-dd}");
        var cells = forOnePerson ? week!.Members.SelectMany(m => m.Cells) : week!.SharedCells;
        var entries = cells.Where(c => c.Date == saturday.ToString("yyyy-MM-dd")).SelectMany(c => c.Routines);
        entries.Select(r => r.Time).Should().BeEquivalentTo(["17:00", "18:00"]);
        (await tasks.RoutineEntryAsync(id, thursday.AddDays(7))).Time.Should().Be("17:00");
        await SucceedsAsync(tasks.Client.DeleteAsync(url));
        (await tasks.AgendaDaysAsync(id, thursday)).Should().Equal(thursday, saturday);
        (await tasks.TasksAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Changing_only_the_time_requires_the_fixed_reminder_to_precede_it()
    {
        var tasks = await CreateAsync(app);
        var request = Weekly(tasks.Home.Id, DayOfWeek.Saturday) with { Time = new(17, 0), Reminder = new(At: new(16, 0)) };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        var day = Today.AddDays(7 + (6 - (int)Today.DayOfWeek + 7) % 7);
        var url = $"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/move";
        await IsRefusedAsync(tasks.Client.PutAsJsonAsync(url, new { date = day, time = "15:00" }), HttpStatusCode.BadRequest);
        (await tasks.RoutineEntryAsync(id, day)).Time.Should().Be("17:00");
        await SucceedsAsync(tasks.Client.PutAsJsonAsync(url, new { date = day, time = "18:00" }));
        (await tasks.RoutineEntryAsync(id, day)).Time.Should().Be("18:00");
    }

    [Theory]
    [InlineData("22:00", "21:58", "21:58")]
    [InlineData("00:00", "08:00", "23:55")]
    public async Task The_preview_uses_the_available_time_before_quiet_hours(string start, string end, string expected)
    {
        var tasks = await CreateAsync(app);
        await SucceedsAsync(tasks.Client.PutAsJsonAsync($"/api/families/{tasks.Home.Id}/settings",
            new DomusMind.Contracts.Family.UpdateFamilySettingsRequest("Synthetic household", "en", null, null,
                QuietHoursStart: start, QuietHoursEnd: end)));
        var preview = await tasks.Client.GetFromJsonAsync<JsonElement>($"/api/routines/reminder-time?familyId={tasks.Home.Id}&at=07:00");
        preview.GetProperty("sentAt").GetString().Should().Be(expected);
        preview.GetProperty("daysBefore").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task The_quiet_hours_preview_shows_the_previous_evening_and_only_an_adult_can_override_it()
    {
        var tasks = await CreateAsync(app);
        var url = $"/api/routines/reminder-time?familyId={tasks.Home.Id}&at=07:00";
        await IsRefusedAsync((await CreateAsync(app)).Client.GetAsync(url), HttpStatusCode.Forbidden);
        var preview = await tasks.Client.GetFromJsonAsync<JsonElement>(url);
        preview.GetProperty("inQuietHours").GetBoolean().Should().BeTrue();
        preview.GetProperty("sentAt").GetString().Should().Be("21:55");
        preview.GetProperty("daysBefore").GetInt32().Should().Be(1);
        preview.GetProperty("canChooseOwnTime").GetBoolean().Should().BeTrue();
        var child = await tasks.Home.Child.Client.GetFromJsonAsync<JsonElement>(url);
        child.GetProperty("canChooseOwnTime").GetBoolean().Should().BeFalse();
        var request = Weekly(tasks.Home.Id, DayOfWeek.Thursday) with { Reminder = new(At: new(7, 0), AtItsOwnTime: true) };
        await IsRefusedAsync(tasks.Home.Child.Client.PostAsJsonAsync("/api/routines", request), HttpStatusCode.Forbidden);
        await IsRefusedAsync(tasks.SendRoutineAsync(request), HttpStatusCode.BadRequest);
        var date = Today.AddDays(7 + (4 - (int)Today.DayOfWeek + 7) % 7);
        var dated = request with { Reminder = request.Reminder! with { OwnTimeDate = date } };
        await IsRefusedAsync(tasks.Home.Child.Client.PostAsJsonAsync("/api/routines", dated), HttpStatusCode.Forbidden);
        var outside = dated with { Time = new(12, 0), Reminder = dated.Reminder! with { At = new(9, 0) } };
        await IsRefusedAsync(tasks.SendRoutineAsync(outside), HttpStatusCode.BadRequest);
        await SucceedsAsync(tasks.SendRoutineAsync(dated));
        var edit = new UpdateRoutineRequest("Reading", "Household", "#112233", "Daily",
            [], [], null, new(12, 0), null, [], null, Reminder: outside.Reminder);
        await IsRefusedAsync(tasks.UpdateRoutineAsync((await tasks.RoutinesAsync()).Single().RoutineId, edit), HttpStatusCode.BadRequest);
        (await tasks.RoutinesAsync()).Single().Reminder.Should().Be(dated.Reminder);
    }

    [Fact]
    public async Task A_routine_reminder_can_be_set_changed_and_cleared()
    {
        var tasks = await CreateAsync(app);
        var request = Weekly(tasks.Home.Id, DayOfWeek.Thursday) with { Time = new(17, 0), Reminder = new(60) };
        var created = await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request));
        (await tasks.RoutinesAsync()).Single().Reminder.Should().Be(request.Reminder);

        var change = new UpdateRoutineRequest("Climbing", "Household", "#112233", "Daily",
            [], [], null, new(17, 0), null, [], null, Reminder: new(At: new(18, 0), PreviousDay: true));
        await SucceedsAsync(tasks.UpdateRoutineAsync(created.RoutineId, change));
        (await tasks.RoutinesAsync()).Single().Reminder.Should().Be(change.Reminder);
        await IsRefusedAsync(tasks.UpdateRoutineAsync(created.RoutineId, change with { Time = null, Reminder = new(60) }), HttpStatusCode.BadRequest);
        await IsRefusedAsync(tasks.UpdateRoutineAsync(created.RoutineId, change with { Reminder = new(At: new(17, 0)) }), HttpStatusCode.BadRequest);
        await SucceedsAsync(tasks.UpdateRoutineAsync(created.RoutineId, change with { Reminder = null }));
        (await tasks.RoutinesAsync()).Single().Reminder.Should().BeNull();
    }

    [Fact]
    public async Task A_reminder_after_the_start_requires_another_time()
    {
        var tasks = await CreateAsync(app);
        var request = Weekly(tasks.Home.Id, DayOfWeek.Thursday) with { Time = new(15, 0), Reminder = new(At: new(16, 0)) };
        var response = await tasks.SendRoutineAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Choose another reminder time");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Skipping_one_Thursday_leaves_the_next_and_can_be_undone(bool forOnePerson)
    {
        var tasks = await CreateAsync(app);
        var request = Weekly(tasks.Home.Id, DayOfWeek.Thursday);
        if (forOnePerson)
            request = request with { Scope = "Members", TargetMemberIds = [tasks.Home.Child.MemberId] };
        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request))).RoutineId;
        var day = Today.AddDays(7 + (4 - (int)Today.DayOfWeek + 7) % 7);
        var url = $"/api/routines/{id}/occurrences/{day:yyyy-MM-dd}/skip";

        await SucceedsAsync(tasks.Client.PutAsync(url, null));
        await SucceedsAsync(tasks.Client.PutAsync(url, null));
        (await tasks.RoutinesAsync()).Single().SkippedDays.Should().Equal(day);
        (await tasks.AgendaDaysAsync(id, day)).Should().BeEmpty();
        (await tasks.AgendaDaysAsync(id, day.AddDays(7))).Should().Equal(day.AddDays(7));
        await IsRefusedAsync((await CreateAsync(app)).Client.DeleteAsync(url), HttpStatusCode.Forbidden);
        await SucceedsAsync(tasks.Client.DeleteAsync(url));
        (await tasks.RoutinesAsync()).Single().SkippedDays.Should().BeEmpty();
        (await tasks.AgendaDaysAsync(id, day)).Should().Equal(day);
        (await tasks.TasksAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task The_last_day_counts_and_clearing_it_restores_only_future_days()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        var change = new UpdateRoutineRequest("Climbing", "Household", "#FFAA00", "Daily",
            [], [], null, null, null, [], null, EndDate: Today.AddDays(1));

        await SucceedsAsync(tasks.UpdateRoutineAsync(id, change));
        (await tasks.RoutinesAsync()).Single().EndDate.Should().Be(Today.AddDays(1));
        (await tasks.AgendaDaysAsync(id, Today)).Should().Equal(Today, Today.AddDays(1));
        await tasks.DaysPassAsync(id, 3);
        await SucceedsAsync(tasks.UpdateRoutineAsync(id, change with { EndDate = null }));
        (await tasks.RoutinesAsync()).Single().EndDate.Should().BeNull();
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-3))).Should().Equal(
            Today.AddDays(-3), Today.AddDays(-2), Today, Today.AddDays(1), Today.AddDays(2), Today.AddDays(3));
    }

    [Fact]
    public async Task A_new_routine_can_end_on_its_first_day()
    {
        var tasks = await CreateAsync(app);
        var request = Weekly(tasks.Home.Id, Today.DayOfWeek) with { EndDate = Today };
        var created = await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(request));

        created.EndDate.Should().Be(Today);
        (await tasks.AgendaDaysAsync(created.RoutineId, Today)).Should().Equal(Today);
        (await tasks.AgendaDaysAsync(created.RoutineId, Today.AddDays(7))).Should().BeEmpty();
    }

    [Fact]
    public async Task A_skip_cannot_change_history_or_create_an_exception_on_an_empty_day()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(Today.AddDays(-1).DayOfWeek);
        await tasks.DaysPassAsync(id, 1);
        foreach (var date in new[] { Today.AddDays(-1), Today })
            await IsRefusedAsync(tasks.Client.PutAsync($"/api/routines/{id}/occurrences/{date:yyyy-MM-dd}/skip", null),
                HttpStatusCode.BadRequest);

        (await tasks.AgendaDaysAsync(id, Today.AddDays(-1))).Should().Equal(Today.AddDays(-1));
        (await tasks.RoutinesAsync()).Single().SkippedDays.Should().BeEmpty();
    }

    [Fact]
    public async Task A_weekly_routine_starts_active_and_appears_on_its_days_without_creating_tasks()
    {
        var tasks = await CreateAsync(app);

        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday, DayOfWeek.Friday);

        (await tasks.RoutinesAsync()).Should().ContainSingle().Which.Status.Should().Be("Active");
        (await tasks.AgendaDaysAsync(id, Monday)).Should().Equal(Tuesday, Friday);
        (await tasks.AgendaDaysAsync(id, Monday.AddDays(7))).Should().Equal(Tuesday.AddDays(7), Friday.AddDays(7));
        (await tasks.TasksAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_without_a_valid_recurrence_is_not_created()
    {
        var tasks = await CreateAsync(app);
        var routine = Weekly(tasks.Home.Id);

        CreateRoutineRequest[] invalid =
        [
            routine,
            routine with { Frequency = "Monthly" },
            routine with { Frequency = "Monthly", DaysOfMonth = [32] },
            routine with { Frequency = "Yearly", DaysOfMonth = [1] },
            routine with { Frequency = "Yearly", MonthOfYear = 5 },
            routine with { Frequency = "Yearly", MonthOfYear = 4, DaysOfMonth = [31] },
        ];
        foreach (var request in invalid) await IsRefusedAsync(tasks.SendRoutineAsync(request), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_for_specific_people_names_them()
    {
        var tasks = await CreateAsync(app);
        var routine = Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { Scope = "Members" };

        await IsRefusedAsync(tasks.SendRoutineAsync(routine), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_does_not_name_people_outside_the_household()
    {
        var tasks = await CreateAsync(app);
        var outsider = (await CreateAsync(app)).Home.Adult.MemberId;
        var routine = Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { Scope = "Members", TargetMemberIds = [outsider] };

        await IsRefusedAsync(tasks.SendRoutineAsync(routine), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task An_updated_routine_appears_as_its_new_definition_says()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday);

        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Recycle the glass", "Members", "#FFAA00",
            "Weekly", [DayOfWeek.Friday], [], null, null, null, [tasks.Home.Child.MemberId], null)));

        var routine = (await tasks.RoutinesAsync()).Should().ContainSingle().Subject;
        routine.RoutineId.Should().Be(id);
        routine.Name.Should().Be("Recycle the glass");
        routine.Scope.Should().Be("Members");
        routine.Color.Should().Be("#FFAA00");
        routine.TargetMemberIds.Should().Equal(tasks.Home.Child.MemberId);
        (await tasks.AgendaDaysAsync(id, Monday)).Should().Equal(Friday);
    }

    [Fact]
    public async Task A_paused_routine_leaves_the_Agenda_until_someone_resumes_it()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday);

        await SucceedsAsync(tasks.PauseAsync(id));
        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Paused");
        (await tasks.AgendaDaysAsync(id, Monday)).Should().BeEmpty();
        await IsRefusedAsync(tasks.PauseAsync(id), HttpStatusCode.Conflict);

        await SucceedsAsync(tasks.ResumeAsync(id));
        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Active");
        (await tasks.AgendaDaysAsync(id, Monday)).Should().Equal(Tuesday);
        await IsRefusedAsync(tasks.ResumeAsync(id), HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_deleted_routine_no_longer_exists_nor_appears_in_the_Agenda(bool paused)
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday);
        if (paused) await SucceedsAsync(tasks.PauseAsync(id));

        await SucceedsAsync(tasks.DeleteRoutineAsync(id));

        (await tasks.RoutinesAsync()).Should().BeEmpty();
        (await tasks.AgendaDaysAsync(id, Monday)).Should().BeEmpty();
        await IsRefusedAsync(tasks.ResumeAsync(id), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_routine_does_not_appear_before_the_day_it_was_created()
    {
        var tasks = await CreateAsync(app);

        var id = await DailyAsync(tasks);

        (await tasks.AgendaDaysAsync(id, Today.AddDays(-6))).Should().Equal(Today);
        (await tasks.AgendaDaysAsync(id, new DateOnly(2020, 1, 6))).Should().BeEmpty();
    }

    [Fact]
    public async Task A_change_of_a_routine_counts_from_its_day()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await tasks.DaysPassAsync(id, 3);

        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Feed the cats", "Household", "#FFAA00",
            "Weekly", [Today.DayOfWeek], [], null, null, null, [], null)));

        (await tasks.AgendaDaysAsync(id, Today.AddDays(-3))).Should().Equal(Today.AddDays(-3), Today.AddDays(-2), Today.AddDays(-1), Today);
        NameAndColour(await tasks.RoutineEntryAsync(id, Today.AddDays(-1))).Should().Be(("Take the bins out", "#A9BCF5"));
        NameAndColour(await tasks.RoutineEntryAsync(id, Today)).Should().Be(("Feed the cats", "#FFAA00"));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(1))).Should().Equal(Today.AddDays(7));
    }

    [Fact]
    public async Task A_resumed_routine_keeps_the_days_before_the_pause_and_does_not_add_those_of_the_pause()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await tasks.DaysPassAsync(id, 2);
        await SucceedsAsync(tasks.PauseAsync(id));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-3))).Should().Equal(Today.AddDays(-2), Today.AddDays(-1));
        await tasks.DaysPassAsync(id, 3);

        await SucceedsAsync(tasks.ResumeAsync(id));

        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Active");
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-6))).Should().Equal(Today.AddDays(-5), Today.AddDays(-4), Today);
        (await tasks.AgendaDaysAsync(id, Today)).Should().HaveCount(7);
    }

    [Fact]
    public async Task A_routine_of_the_31st_skips_a_shorter_month_and_one_of_the_last_day_does_not()
    {
        var tasks = await CreateAsync(app);
        var monthly = Weekly(tasks.Home.Id) with { Frequency = "Monthly" };
        var only31 = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(monthly with { DaysOfMonth = [31] }))).RoutineId;
        var last = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(monthly with { LastDayOfMonth = true }))).RoutineId;

        foreach (var (month, day31) in new[] { (3, true), (4, false), (5, true) })
        {
            var end = new DateOnly(2027, month, 1).AddMonths(1).AddDays(-1);
            (await tasks.AgendaDaysAsync(last, end.AddDays(-6))).Should().Equal(end);
            (await tasks.AgendaDaysAsync(only31, end.AddDays(-6))).Should().Equal(day31 ? [end] : []);
        }
        (await tasks.AgendaDaysAsync(last, new DateOnly(2028, 2, 23))).Should().Equal(new DateOnly(2028, 2, 29));
    }

    [Fact]
    public async Task A_routine_shows_its_time_span_and_its_Area()
    {
        var tasks = await CreateAsync(app);
        var area = await tasks.CreateAreaAsync("Pets");

        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(Weekly(tasks.Home.Id, DayOfWeek.Tuesday)
            with { Time = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 0), AreaId = area }))).RoutineId;

        var routine = (await tasks.RoutinesAsync()).Single();
        (routine.Time, routine.EndTime, routine.AreaId).Should().Be((new TimeOnly(18, 0), new TimeOnly(19, 0), area));
        var shown = await tasks.RoutineEntryAsync(id, Tuesday);
        (shown.Time, shown.EndTime).Should().Be(("18:00", "19:00"));
    }

    [Fact]
    public async Task A_routine_that_ends_without_a_start_or_before_it_is_not_created()
    {
        var tasks = await CreateAsync(app);
        var routine = Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { EndTime = new TimeOnly(17, 0) };

        await IsRefusedAsync(tasks.SendRoutineAsync(routine), HttpStatusCode.BadRequest);
        await IsRefusedAsync(tasks.SendRoutineAsync(routine with { Time = new TimeOnly(18, 0) }), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_paused_until_a_date_is_active_again_on_that_date()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await tasks.DaysPassAsync(id, 1);

        await SucceedsAsync(tasks.PauseAsync(id, Today.AddDays(3)));

        var paused = (await tasks.RoutinesAsync()).Single();
        (paused.Status, paused.PausedUntil).Should().Be(("Paused", Today.AddDays(3)));
        DateOnly[] expected = [Today.AddDays(-1), Today.AddDays(3), Today.AddDays(4), Today.AddDays(5)];
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-1))).Should().Equal(expected);

        await tasks.DaysPassAsync(id, 3);
        var active = (await tasks.RoutinesAsync()).Single();
        (active.Status, active.PausedUntil).Should().Be(("Active", null));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-4))).Should().Equal(expected.Select(day => day.AddDays(-3)));
        await IsRefusedAsync(tasks.ResumeAsync(id), HttpStatusCode.Conflict);

        await SucceedsAsync(tasks.PauseAsync(id));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-4))).Should().Equal(Today.AddDays(-4));
    }

    [Fact]
    public async Task A_person_can_end_a_dated_pause_before_its_date()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await SucceedsAsync(tasks.PauseAsync(id, Today.AddDays(5)));

        await SucceedsAsync(tasks.ResumeAsync(id));

        (await tasks.RoutinesAsync()).Single().PausedUntil.Should().BeNull();
        (await tasks.AgendaDaysAsync(id, Today)).Should().HaveCount(7);
    }

    [Fact]
    public async Task A_pause_does_not_last_until_a_day_that_has_come()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);

        await IsRefusedAsync(tasks.PauseAsync(id, Today), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Active");
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static (string, string) NameAndColour(WeeklyGridRoutineItem shown) => (shown.Name, shown.Color);

    private static async Task<Guid> DailyAsync(TasksHousehold tasks) =>
        (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(Weekly(tasks.Home.Id) with { Frequency = "Daily" }))).RoutineId;
}
