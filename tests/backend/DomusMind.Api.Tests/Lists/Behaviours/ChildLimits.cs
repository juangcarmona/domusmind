using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Api.Tests.Tasks.Behaviours;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Api.Tests.Lists.Behaviours.ListsHousehold;

namespace DomusMind.Api.Tests.Lists.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class ChildLimits(ComposedApp app)
{
    [Fact]
    public async Task A_child_can_check_any_item_and_remove_only_their_own()
    {
        var lists = await CreateAsync(app);
        var child = lists.Home.Child.Client;
        var list = await lists.CreateListAsync();
        var bread = await lists.AddAsync(list, "Bread");
        var path = $"/api/shared-lists/{list}/items";
        var pears = await child.PostAsJsonAsync(path, new AddItemToListRequest("Pears", null, null));
        var own = (await pears.Content.ReadFromJsonAsync<AddItemToListResponse>())!.ItemId;
        await SucceedsAsync(lists.UpdateAsync(list, own, "Green pears", null, null));
        await SucceedsAsync(child.PostAsJsonAsync($"{path}/{bread}/toggle", new ToggleListItemRequest()));
        (await lists.ItemAsync(list, bread)).Checked.Should().BeTrue();
        await SucceedsAsync(child.PostAsJsonAsync($"{path}/{bread}/toggle", new ToggleListItemRequest()));
        await IsRefusedAsync(child.DeleteAsync($"{path}/{bread}"), HttpStatusCode.Forbidden);
        await SucceedsAsync(child.DeleteAsync($"{path}/{own}"));
        (await lists.OpenAsync(list)).Items.Should().ContainSingle().Which.ItemId.Should().Be(bread);
    }

    [Fact]
    public async Task A_child_can_archive_and_delete_their_list_including_other_peoples_items()
    {
        var lists = await CreateAsync(app);
        var child = lists.Home.Child.Client;
        var other = await lists.CreateListAsync();
        await IsRefusedAsync(child.PostAsync($"/api/shared-lists/{other}/archive", null), HttpStatusCode.Forbidden);
        await IsRefusedAsync(child.DeleteAsync($"/api/shared-lists/{other}"), HttpStatusCode.Forbidden);
        var created = await child.PostAsJsonAsync("/api/shared-lists", new CreateListRequest(lists.Home.Id, "Picnic", null, null, null));
        var own = (await created.Content.ReadFromJsonAsync<CreateListResponse>())!.ListId;
        await lists.AddAsync(own, "Water");
        await SucceedsAsync(child.PostAsync($"/api/shared-lists/{own}/archive", null));
        await SucceedsAsync(lists.RestoreAsync(own));
        await SucceedsAsync(child.DeleteAsync($"/api/shared-lists/{own}"));
        (await lists.ActiveListsAsync()).Should().ContainSingle().Which.Id.Should().Be(other);
    }

    [Fact]
    public async Task Area_ownership_and_task_assignment_do_not_grant_removal()
    {
        var tasks = await TasksHousehold.CreateAsync(app);
        var child = tasks.Home.Child;
        var area = await tasks.CreateAreaAsync("Garden");
        await IsRefusedAsync(child.Client.PostAsync($"/api/responsibility-domains/{area}/archive", null), HttpStatusCode.Forbidden);
        var ownArea = await child.Client.PostAsJsonAsync("/api/responsibility-domains",
            new { familyId = tasks.Home.Id, name = "Plants", primaryOwnerId = tasks.Home.Adult.MemberId });
        var id = (await ownArea.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("responsibilityDomainId").GetGuid();
        await SucceedsAsync(child.Client.PostAsync($"/api/responsibility-domains/{id}/archive", null));
        var task = await tasks.CreateTaskAsync(assignee: child.MemberId);
        await IsRefusedAsync(child.Client.PostAsync($"/api/tasks/{task}/cancel", null), HttpStatusCode.Forbidden);
        await SucceedsAsync(child.Client.PostAsync($"/api/tasks/{task}/complete", null));
        var ownTask = await child.Client.PostAsJsonAsync("/api/tasks",
            new { familyId = tasks.Home.Id, title = "Water flowers", areaId = area, assigneeId = tasks.Home.Adult.MemberId });
        var ownId = (await ownTask.Content.ReadFromJsonAsync<DomusMind.Contracts.Tasks.CreateTaskResponse>())!.TaskId;
        await SucceedsAsync(child.Client.PostAsync($"/api/tasks/{ownId}/cancel", null));
        var routine = await tasks.CreateRoutineAsync(DayOfWeek.Monday);
        await IsRefusedAsync(child.Client.DeleteAsync($"/api/routines/{routine}"), HttpStatusCode.Forbidden);
        var ownRoutine = await child.Client.PostAsJsonAsync("/api/routines", TasksHousehold.Weekly(tasks.Home.Id, DayOfWeek.Friday));
        var routineId = (await ownRoutine.Content.ReadFromJsonAsync<DomusMind.Contracts.Tasks.CreateRoutineResponse>())!.RoutineId;
        await SucceedsAsync(child.Client.DeleteAsync($"/api/routines/{routineId}"));
    }

    [Fact]
    public async Task Only_an_adult_can_remove_entries_with_no_recorded_creator()
    {
        var lists = await CreateAsync(app);
        var list = await lists.CreateListAsync();
        var item = await lists.AddAsync(list, "Rice");
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE lists.shared_list_items SET created_by_member_id = NULL WHERE id = {item}");
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE lists.shared_lists SET created_by_member_id = NULL WHERE id = {list}");

        var child = lists.Home.Child.Client;
        await IsRefusedAsync(child.DeleteAsync($"/api/shared-lists/{list}/items/{item}"), HttpStatusCode.Forbidden);
        await IsRefusedAsync(child.DeleteAsync($"/api/shared-lists/{list}"), HttpStatusCode.Forbidden);
        await IsRefusedAsync(child.PostAsync($"/api/shared-lists/{list}/archive", null), HttpStatusCode.Forbidden);
        await SucceedsAsync(lists.RemoveAsync(list, item));
        await SucceedsAsync(lists.Home.Adult.Client.DeleteAsync($"/api/shared-lists/{list}"));
    }
}
