using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.HouseholdAssets.Persistence;

public sealed class HouseholdAssetsDbContextFactory : IDesignTimeDbContextFactory<HouseholdAssetsDbContext>
{
    public HouseholdAssetsDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true).AddEnvironmentVariables().Build();
        var connectionString = configuration.GetConnectionString("domusmind")
            ?? throw new InvalidOperationException("Connection string 'domusmind' was not found.");
        var builder = new DbContextOptionsBuilder<HouseholdAssetsDbContext>();
        builder.UseNpgsql(connectionString, options =>
            options.MigrationsHistoryTable("__EFMigrationsHistory", HouseholdAssetsDbContext.Schema));
        return new HouseholdAssetsDbContext(builder.Options);
    }
}
