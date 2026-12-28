using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Responsibilities.Persistence;

internal sealed class ResponsibilitiesDbContextFactory : IDesignTimeDbContextFactory<ResponsibilitiesDbContext>
{
    public ResponsibilitiesDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var connectionString = configuration.GetConnectionString("domusmind")
            ?? throw new InvalidOperationException("Connection string 'domusmind' was not found.");
        return new ResponsibilitiesDbContext(ResponsibilitiesPersistence.Options(connectionString));
    }
}
