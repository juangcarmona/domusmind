using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Inbox.Persistence;

internal sealed class InboxDbContextFactory : IDesignTimeDbContextFactory<InboxDbContext>
{
    public InboxDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var connectionString = configuration.GetConnectionString("domusmind")
            ?? throw new InvalidOperationException("Connection string 'domusmind' was not found.");
        return new InboxDbContext(InboxPersistence.Options(connectionString));
    }
}
