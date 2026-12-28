using DomusMind.Domain.MealPlanning.Entities;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning.Persistence;

internal sealed class MealPlanningDbContext(DbContextOptions<MealPlanningDbContext> options) : DbContext(options)
{
    public const string Schema = "mealplanning";

    public DbSet<MealPlan> MealPlans => Set<MealPlan>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<WeeklyTemplate> WeeklyTemplates => Set<WeeklyTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MealPlanningDbContext).Assembly);
    }
}
