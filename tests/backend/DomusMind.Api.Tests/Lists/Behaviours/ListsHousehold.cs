using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Lists.Behaviours;

/// <summary>
/// A household that uses its lists only through the API of the composed application, on PostgreSQL. The tests of this folder check
/// one Structured Behaviour each, from its Given to every outcome of its Then, and their files cite it from a sidecar.
/// </summary>
internal sealed class ListsHousehold(Household home)
{
    public Household Home { get; } = home;
    public HttpClient Client => Home.Manager.Client;

    public static async Task<ListsHousehold> CreateAsync(ComposedApp app) => new(await Household.CreateAsync(app));

    public async Task<Guid> CreateListAsync(string name = "Weekly shopping", Guid? plan = null)
    {
        using var response = await Client.PostAsJsonAsync("/api/shared-lists", new CreateListRequest(Home.Id, name, null, null, plan));
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<CreateListResponse>())!.ListId;
    }

    public async Task<Guid> AddAsync(Guid list, string name, string? quantity = null, string? note = null)
    {
        using var response = await SendAddAsync(list, name, quantity, note);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<AddItemToListResponse>())!.ItemId;
    }

    public Task<HttpResponseMessage> SendAddAsync(Guid list, string name, string? quantity = null, string? note = null) =>
        Client.PostAsJsonAsync($"/api/shared-lists/{list}/items", new AddItemToListRequest(name, quantity, note));

    public Task<HttpResponseMessage> ToggleAsync(Guid list, Guid item) =>
        Client.PostAsJsonAsync($"/api/shared-lists/{list}/items/{item}/toggle", new ToggleListItemRequest());

    public Task<HttpResponseMessage> RemoveAsync(Guid list, Guid item) => Client.DeleteAsync($"/api/shared-lists/{list}/items/{item}");

    public Task<HttpResponseMessage> ReorderAsync(Guid list, params Guid[] items) =>
        Client.PatchAsJsonAsync($"/api/shared-lists/{list}/items/order", new ReorderListItemsRequest(items));

    public Task<HttpResponseMessage> StarAsync(Guid list, Guid item) =>
        Client.PatchAsJsonAsync($"/api/shared-lists/{list}/items/{item}/importance", new SetItemImportanceRequest(true));

    public Task<HttpResponseMessage> UpdateAsync(Guid list, Guid item, string name, string? quantity, string? note) =>
        Client.PatchAsJsonAsync($"/api/shared-lists/{list}/items/{item}", new UpdateListItemRequest(name, quantity, note));

    public Task<HttpResponseMessage> ScheduleAsync(Guid list, Guid item, SetItemTemporalRequest timing) =>
        Client.PatchAsJsonAsync($"/api/shared-lists/{list}/items/{item}/temporal", timing);

    public Task<HttpResponseMessage> ClearScheduleAsync(Guid list, Guid item) =>
        Client.DeleteAsync($"/api/shared-lists/{list}/items/{item}/temporal");

    public Task<HttpResponseMessage> UpdateListAsync(Guid list, string? name = null, bool clearPlan = false) =>
        Client.PatchAsJsonAsync($"/api/shared-lists/{list}", new UpdateListRequest(name, null, false, null, clearPlan, null, null, false));

    public Task<HttpResponseMessage> ArchiveAsync(Guid list) => Client.PostAsync($"/api/shared-lists/{list}/archive", null);

    public Task<HttpResponseMessage> RestoreAsync(Guid list) => Client.PostAsync($"/api/shared-lists/{list}/restore", null);

    public async Task<GetListDetailResponse> OpenAsync(Guid list) =>
        (await Client.GetFromJsonAsync<GetListDetailResponse>($"/api/shared-lists/{list}"))!;

    public async Task<ListItemDetail> ItemAsync(Guid list, Guid item) => (await OpenAsync(list)).Items.Single(i => i.ItemId == item);

    public async Task<IReadOnlyList<ListSummary>> ActiveListsAsync() =>
        (await Client.GetFromJsonAsync<GetFamilyListsResponse>($"/api/shared-lists/family/{Home.Id}"))!.Lists;

    public async Task<IReadOnlyList<ListSummary>> ArchivedListsAsync() =>
        (await Client.GetFromJsonAsync<GetFamilyListsResponse>($"/api/shared-lists/family/{Home.Id}?archivedOnly=true"))!.Lists;

    /// <summary>What the Agenda shows for the whole household on one day.</summary>
    public async Task<WeeklyGridCell> AgendaAsync(DateOnly day)
    {
        var week = (await Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{Home.Id}/weekly-grid?weekStart={day:yyyy-MM-dd}"))!;
        return week.SharedCells.Single(cell => cell.Date == day.ToString("yyyy-MM-dd"));
    }

    /// <summary>The days of the seven that start on the given one on which the Agenda shows the item.</summary>
    public async Task<DateOnly[]> AgendaDaysAsync(Guid item, DateOnly from)
    {
        var week = (await Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{Home.Id}/weekly-grid?weekStart={from:yyyy-MM-dd}"))!;
        return [.. week.SharedCells.Where(cell => cell.ListItems.Any(i => i.ItemId == item)).Select(cell => DateOnly.Parse(cell.Date))];
    }

    /// <summary>The same as <see cref="AgendaDaysAsync(Guid, DateOnly)"/> for a longer time, both days included.</summary>
    public async Task<DateOnly[]> AgendaDaysAsync(Guid item, DateOnly from, DateOnly to)
    {
        var days = new List<DateOnly>();
        for (var week = from; week <= to; week = week.AddDays(7)) days.AddRange(await AgendaDaysAsync(item, week));
        return [.. days.Where(day => day <= to)];
    }

    /// <summary>The days on which the agenda of the manager shows the item, both days included.</summary>
    public async Task<DateOnly[]> MemberAgendaDaysAsync(Guid item, DateOnly from, DateOnly to)
    {
        var agenda = (await Client.GetFromJsonAsync<MemberAgendaResponse>(
            $"/api/families/{Home.Id}/members/{Home.Manager.MemberId}/agenda?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}"))!;
        return [.. agenda.Items.Where(entry => entry.ListItemId == item).Select(entry => DateOnly.FromDateTime(entry.StartsAtUtc))];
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
}
