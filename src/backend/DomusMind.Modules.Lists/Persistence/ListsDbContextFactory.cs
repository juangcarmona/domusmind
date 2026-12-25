using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Lists.Persistence;

internal sealed class ListsDbContextFactory : IDesignTimeDbContextFactory<ListsDbContext>
{
    public ListsDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var connectionString = configuration.GetConnectionString("domusmind")
            ?? throw new InvalidOperationException("Connection string 'domusmind' was not found.");
        return new ListsDbContext(ListsPersistence.Options(connectionString));
    }
}
