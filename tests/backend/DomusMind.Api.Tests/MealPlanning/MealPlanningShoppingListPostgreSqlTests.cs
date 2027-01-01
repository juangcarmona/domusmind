using DomusMind.Modules.Family;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.Events;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.MealPlanning;
using DomusMind.Modules.MealPlanning.Contracts;
using DomusMind.Modules.MealPlanning.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.MealPlanning;

/// <summary>The shopping-list request crosses Meal Planning, the core event log and Lists on one PostgreSQL transaction.</summary>
public sealed class MealPlanningShoppingListPostgreSqlTests
{
    private sealed class AllowAll : IFamilyAuthorizationService
    {
        public Task<bool> CanAccessFamilyAsync(Guid userId, Guid familyId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class FailingSource : IShoppingListSourceReader
    {
        public Task<IReadOnlyList<ShoppingListIngredient>> GetIngredientsAsync(Guid mealPlanId, Guid familyId,
            CancellationToken cancellationToken) => throw new InvalidOperationException("Synthetic Lists failure.");
    }

    private static ServiceProvider Compose(string connectionString, bool failingReaction)
    {
        var services = new ServiceCollection();
        services.AddDbContext<DomusMindDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IDomusMindDbContext>(sp => sp.GetRequiredService<DomusMindDbContext>());
        services.AddFamilyPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = connectionString }).Build());
        services.AddScoped<IHouseholdReader, HouseholdReader>();
        services.AddMealPlanningPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = connectionString }).Build());
        if (failingReaction) services.AddScoped<IShoppingListSourceReader, FailingSource>();
        else services.AddScoped<IShoppingListSourceReader, ShoppingListSourceReader>();
        services.AddListsPersistence(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:domusmind"] = connectionString }).Build());
        services.AddScoped<IListItemCountReader, ListItemCountReader>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IEventLogWriter, EventLogWriter>();
        services.AddScoped<IDomainEventHandler<ShoppingListRequested>, CreateShoppingListFromMealPlan>();
        services.AddScoped<IFamilyAuthorizationService, AllowAll>();
        return services.BuildServiceProvider();
    }

    private static async Task<(Guid PlanId, Guid FamilyId)> SeedAsync(string connectionString)
    {
        var now = DateTime.UtcNow;
        var family = FamilyId.New();
        var pasta = Recipe.Create(RecipeId.New(), family, "Pasta", null, null, null, null, false, null, null, now);
        pasta.AddIngredient(Ingredient.Create(IngredientId.New(), "Flour", pasta.Id, 500, "g", now));
        pasta.AddIngredient(Ingredient.Create(IngredientId.New(), "Sugar", pasta.Id, 2, "tbsp", now));
        var bread = Recipe.Create(RecipeId.New(), family, "Bread", null, null, null, null, false, null, null, now);
        bread.AddIngredient(Ingredient.Create(IngredientId.New(), "flour", bread.Id, 1, "G", now));
        var plan = MealPlan.Create(MealPlanId.New(), family, new DateOnly(2026, 10, 12), true, now);
        plan.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Monday, MealType.Dinner, MealSourceType.Recipe,
            pasta.Id, null, null, false, false, now);
        plan.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Tuesday, MealType.Dinner, MealSourceType.Recipe,
            bread.Id, null, null, false, false, now);
        await using var module = MealPlanningPostgreSqlDatabase.CreateModule(connectionString);
        module.Set<Recipe>().AddRange(pasta, bread);
        module.Set<MealPlan>().Add(plan);
        await module.SaveChangesAsync();
        return (plan.Id.Value, family.Value);
    }

    private static async Task<Guid> LinkMemberAsync(IServiceProvider scope, Guid familyId)
    {
        var db = scope.GetRequiredService<FamilyDbContext>();
        await db.Database.MigrateAsync();
        var user = Guid.NewGuid();
        var family = Domain.Family.Family.Create(FamilyId.From(familyId), FamilyName.Create("Kitchen"), "en", DateTime.UtcNow);
        var member = MemberId.New();
        family.AddMember(member, MemberName.Create("Mira"), MemberRole.Child, DateTime.UtcNow);
        family.LinkMemberAccount(member, user, DateTime.UtcNow);
        db.Families.Add(family);
        await db.SaveChangesAsync();
        return user;
    }

    private static RequestShoppingList.RequestShoppingListCommandHandler Handler(IServiceProvider scope) =>
        new(scope.GetRequiredService<MealPlanningDbContext>(), scope.GetRequiredService<IEventLogWriter>(),
            scope.GetRequiredService<IFamilyAuthorizationService>(), scope.GetRequiredService<IHouseholdReader>(), scope.GetRequiredService<IListItemCountReader>());

    [Fact]
    public async Task Request_persists_the_plan_the_event_log_and_the_Lists_reaction_together()
    {
        await using var database = await MealPlanningPostgreSqlDatabase.CreateAsync(migrateModule: true);
        var (planId, familyId) = await SeedAsync(database.ConnectionString);
        await using var provider = Compose(database.ConnectionString, failingReaction: false);
        await using var scope = provider.CreateAsyncScope();

        var user = await LinkMemberAsync(scope.ServiceProvider, familyId);
        var response = await Handler(scope.ServiceProvider).Handle(
            new RequestShoppingList.RequestShoppingListCommand(planId, familyId, "Groceries", user),
            CancellationToken.None);

        response.ItemCount.Should().Be(2);
        (await database.CountAsync($"SELECT count(*) FROM mealplanning.meal_plans WHERE id = '{planId}' AND shopping_list_id = '{response.ShoppingListId}' AND shopping_list_version = 1"))
            .Should().Be(1);
        (await database.CountAsync($"SELECT count(*) FROM lists.shared_lists WHERE id = '{response.ShoppingListId}' AND linked_entity_type = 'MealPlan'"))
            .Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM public.event_log WHERE \"EventType\" = 'ShoppingListRequested' AND \"Module\" = 'MealPlanning'"))
            .Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM public.event_log WHERE \"EventType\" = 'ListCreated' AND \"Module\" = 'Lists'"))
            .Should().Be(1);

        // Flour: 500 g for Pasta plus 1 g for Bread (the unit matches case-insensitively).
        (await database.CountAsync($"SELECT count(*) FROM lists.shared_list_items i JOIN lists.shared_lists l ON l.id = i.shared_list_id WHERE l.id = '{response.ShoppingListId}' AND lower(i.name) = 'flour' AND lower(i.quantity) = '501 g'"))
            .Should().Be(1);

        var redelivered = new ShoppingListRequested(Guid.NewGuid(), planId, familyId, response.ShoppingListId,
            "Groceries", DateTime.UtcNow);
        await scope.ServiceProvider.GetRequiredService<IDomainEventHandler<ShoppingListRequested>>()
            .Handle(redelivered, CancellationToken.None);
        (await database.CountAsync("SELECT count(*) FROM lists.shared_lists")).Should().Be(1);
    }

    [Fact]
    public async Task A_failing_Lists_reaction_leaves_no_plan_change_and_no_event_rows()
    {
        await using var database = await MealPlanningPostgreSqlDatabase.CreateAsync(migrateModule: true);
        var (planId, familyId) = await SeedAsync(database.ConnectionString);
        await using var provider = Compose(database.ConnectionString, failingReaction: true);
        await using var scope = provider.CreateAsyncScope();

        var user = await LinkMemberAsync(scope.ServiceProvider, familyId);
        var request = () => Handler(scope.ServiceProvider).Handle(
            new RequestShoppingList.RequestShoppingListCommand(planId, familyId, null, user),
            CancellationToken.None);

        await request.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Synthetic Lists failure*");
        (await database.CountAsync($"SELECT count(*) FROM mealplanning.meal_plans WHERE id = '{planId}' AND shopping_list_id IS NULL AND shopping_list_version = 0"))
            .Should().Be(1);
        (await database.CountAsync("SELECT count(*) FROM public.event_log")).Should().Be(0);
        (await database.CountAsync("SELECT count(*) FROM lists.shared_lists")).Should().Be(0);
    }
}
