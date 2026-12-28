using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.MealPlanning.Persistence;

internal static class MealPlanningPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", MealPlanningDbContext.Schema));

    public static DbContextOptions<MealPlanningDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<MealPlanningDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
