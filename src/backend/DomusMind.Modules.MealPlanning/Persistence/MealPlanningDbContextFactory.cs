using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.MealPlanning.Persistence;

internal sealed class MealPlanningDbContextFactory : IDesignTimeDbContextFactory<MealPlanningDbContext>
{
    public MealPlanningDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var connectionString = configuration.GetConnectionString("domusmind")
            ?? throw new InvalidOperationException("Connection string 'domusmind' was not found.");
        return new MealPlanningDbContext(MealPlanningPersistence.Options(connectionString));
    }
}
