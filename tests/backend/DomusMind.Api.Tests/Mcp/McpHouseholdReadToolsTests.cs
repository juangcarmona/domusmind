using System.Text.Json;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Contracts.Tasks;
using DomusMind.Mcp.Authorization;
using DomusMind.Mcp.Tools;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Api.Tests.Mcp;

public sealed class McpHouseholdReadToolsTests
{
    private static readonly Guid HouseholdId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid UserId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Lists_get_uses_the_token_household_for_summaries_and_detail_lookup()
    {
        var dispatcher = new HouseholdReadDispatcher();

        var summaries = await DomusMindHouseholdReadTools.ListsGet(
            new StubIdentityAccessor(), dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);

        Assert.NotEqual(true, summaries.IsError);
        Assert.Equal("Groceries", summaries.StructuredContent!.Value.GetProperty("lists")[0].GetProperty("name").GetString());

        var detail = await DomusMindHouseholdReadTools.ListsGet(
            new StubIdentityAccessor(), dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None,
            dispatcher.ListId.ToString());

        Assert.NotEqual(true, detail.IsError);
        Assert.Equal(HouseholdId, dispatcher.ExpectedDetailFamilyId);
        Assert.Equal("Milk", detail.StructuredContent!.Value.GetProperty("list").GetProperty("items")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Lists_get_reports_a_missing_list_without_exposing_exception_details()
    {
        var dispatcher = new HouseholdReadDispatcher { MissingList = true };
        var result = await DomusMindHouseholdReadTools.ListsGet(
            new StubIdentityAccessor(), dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None,
            dispatcher.ListId.ToString());

        Assert.True(result.IsError);
        Assert.Equal("NOT_FOUND", result.StructuredContent!.Value.GetProperty("code").GetString());
        Assert.DoesNotContain(nameof(ListException), result.StructuredContent.Value.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Meal_plan_get_rejects_wrong_week_boundary_and_orders_slots_from_household_first_day()
    {
        var dispatcher = new HouseholdReadDispatcher
        {
            Family = new FamilyResponse(HouseholdId, "Home", "en", DateTime.UtcNow, 2, "sunday", "yyyy-MM-dd"),
            MealSlots = CreateMealSlots()
        };

        var invalid = await DomusMindHouseholdReadTools.MealPlanGet(
            "2026-10-19", new StubIdentityAccessor(), dispatcher, dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);
        Assert.True(invalid.IsError);
        Assert.Equal("INVALID_INPUT", invalid.StructuredContent!.Value.GetProperty("code").GetString());

        var valid = await DomusMindHouseholdReadTools.MealPlanGet(
            "2026-10-18", new StubIdentityAccessor(), dispatcher, dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);
        Assert.NotEqual(true, valid.IsError);
        var slots = valid.StructuredContent!.Value.GetProperty("mealPlan").GetProperty("slots");
        AssertMealSequence(slots, ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"]);

        dispatcher.Family = dispatcher.Family with { FirstDayOfWeek = "monday" };
        dispatcher.MealSlots = Enumerable.Range(0, 35)
            .Select(index => new MealSlotDetail(
                Days[index / 5],
                Meals[index % 5],
                "Unplanned", null, null, null, false, false))
            .ToArray();
        var monday = await DomusMindHouseholdReadTools.MealPlanGet(
            "2026-10-19", new StubIdentityAccessor(), dispatcher, dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);
        Assert.NotEqual(true, monday.IsError);
        Assert.Equal(35, monday.StructuredContent!.Value.GetProperty("mealPlan").GetProperty("slots").GetArrayLength());
        AssertMealSequence(monday.StructuredContent.Value.GetProperty("mealPlan").GetProperty("slots"),
            ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]);

        dispatcher.Family = dispatcher.Family with { FirstDayOfWeek = null };
        var unset = await DomusMindHouseholdReadTools.MealPlanGet(
            "2026-10-19", new StubIdentityAccessor(), dispatcher, dispatcher,
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);
        Assert.True(unset.IsError);
        Assert.Equal("INVALID_INPUT", unset.StructuredContent!.Value.GetProperty("code").GetString());
    }

    private static readonly string[] Days = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
    private static readonly string[] Meals = ["Breakfast", "MidMorningSnack", "Lunch", "AfternoonSnack", "Dinner"];

    private static void AssertMealSequence(JsonElement slots, IReadOnlyList<string> days)
    {
        Assert.Equal(35, slots.GetArrayLength());
        var meals = new[] { "Breakfast", "MidMorningSnack", "Lunch", "AfternoonSnack", "Dinner" };
        for (var index = 0; index < slots.GetArrayLength(); index++)
        {
            Assert.Equal(days[index / meals.Length], slots[index].GetProperty("dayOfWeek").GetString());
            Assert.Equal(meals[index % meals.Length], slots[index].GetProperty("mealType").GetString());
        }
    }

    private static IReadOnlyList<MealSlotDetail> CreateMealSlots()
        => Enumerable.Range(0, 35)
            .Select(index => new MealSlotDetail(
                Days[index / 5],
                Meals[index % 5],
                "Unplanned", null, null, null, false, false))
            .ToArray();

    [Fact]
    public async Task Routines_and_areas_get_return_domain_owned_read_models()
    {
        var dispatcher = new HouseholdReadDispatcher();
        var routines = await DomusMindHouseholdReadTools.RoutinesGet(
            new StubIdentityAccessor(), new StubRoutineQueries(),
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);
        var areas = await DomusMindHouseholdReadTools.AreasGet(
            new StubIdentityAccessor(), new HouseholdAreasStub(),
            NullLogger<DomusMindHouseholdReadTools>.Instance, CancellationToken.None);

        Assert.NotEqual(true, routines.IsError);
        Assert.Equal("Morning", routines.StructuredContent!.Value.GetProperty("routines")[0].GetProperty("name").GetString());
        Assert.NotEqual(true, areas.IsError);
        Assert.Equal("Food", areas.StructuredContent!.Value.GetProperty("areas")[0].GetProperty("name").GetString());
    }

    private sealed class StubIdentityAccessor : IMcpRequestIdentityAccessor
    {
        public bool TryGet(out McpRequestIdentity identity)
        {
            identity = new McpRequestIdentity(UserId, HouseholdId, "test-client", "test-trace",
                new HashSet<string>(["mcp.read"]));
            return true;
        }
    }

    private sealed class StubRoutineQueries : IRoutineQueries
    {
        public Task<RoutineListResponse> ListAsync(Guid familyId, Guid requestedByUserId, CancellationToken cancellationToken)
            => Task.FromResult(new RoutineListResponse([
                new RoutineListItem(Guid.NewGuid(), HouseholdId, "Morning", "Household", "Maintenance", "blue", "Daily", [], [], null, null, null, [], "Active", null, DateTime.UtcNow)]));
    }

    private sealed class HouseholdAreasStub : IHouseholdResponsibilityReader
    {
        public Task<HouseholdAreasResponse> GetAreasAsync(Guid familyId, Guid requestedByUserId, bool archivedOnly,
            CancellationToken cancellationToken) => Task.FromResult(new HouseholdAreasResponse([
                new HouseholdAreaItem(Guid.NewGuid(), "Food", "green", UserId, "Alex", [], false)]));

        public Task<ResponsibilityVisibilityResponse> GetVisibilityAsync(Guid familyId, Guid requestedByUserId,
            CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class HouseholdReadDispatcher : IFamilyQueries, IListQueries, IMealPlanQueries
    {
        public Task<GetMealPlanResponse> GetMealPlanByWeekAsync(Guid familyId, DateOnly weekStart,
            Guid requestedByUserId, CancellationToken cancellationToken) =>
            Task.FromResult(new GetMealPlanResponse(new MealPlanDetail(
                Guid.NewGuid(), HouseholdId, new DateOnly(2026, 10, 18), new DateOnly(2026, 10, 24),
                "Draft", null, null, 0, null, MealSlots)));

        public Guid ListId { get; } = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        public Guid? ExpectedDetailFamilyId { get; private set; }
        public bool MissingList { get; init; }
        public FamilyResponse Family { get; set; } = new(HouseholdId, "Home", "en", DateTime.UtcNow, 2, "monday", "yyyy-MM-dd");
        public IReadOnlyList<MealSlotDetail> MealSlots { get; set; } = CreateMealSlots();

        public Task<FamilyResponse> GetFamilyAsync(Guid familyId, Guid requestedByUserId, CancellationToken cancellationToken) =>
            Task.FromResult(Family);

        public Task<FamilyResponse> GetMyFamilyAsync(Guid requestedByUserId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyCollection<MemberDirectoryItemResponse>> GetMembersAsync(Guid familyId, Guid requestedByUserId,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<HouseholdTimelineResponse> GetHouseholdTimelineAsync(Guid familyId, Guid requestedByUserId,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<GetFamilyListsResponse> GetFamilyListsAsync(Guid familyId, Guid requestedByUserId,
            CancellationToken cancellationToken) => Task.FromResult(new GetFamilyListsResponse([
                new ListSummary(ListId, "Groceries", "Shopping", null, null, 1)]));

        public Task<GetListDetailResponse> GetListDetailAsync(Guid listId, Guid requestedByUserId,
            Guid? expectedFamilyId, CancellationToken cancellationToken) => Task.FromResult(Detail(expectedFamilyId));

        private GetListDetailResponse Detail(Guid? expectedFamilyId)
        {
            ExpectedDetailFamilyId = expectedFamilyId;
            if (MissingList)
                throw new ListException(ListErrorCode.ListNotFound, "synthetic list detail");
            return new GetListDetailResponse(
                ListId, "Groceries", "Shopping", "green", null, null, null, 1,
                [new ListItemDetail(Guid.NewGuid(), "Milk", false, null, null, 0, false, null, null, null)]);
        }
    }
}
