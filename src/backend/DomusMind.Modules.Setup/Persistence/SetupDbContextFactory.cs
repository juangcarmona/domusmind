using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace DomusMind.Modules.Setup.Persistence;
internal sealed class SetupDbContextFactory : IDesignTimeDbContextFactory<SetupDbContext>
{
    public SetupDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__domusmind")
            ?? throw new InvalidOperationException("ConnectionStrings__domusmind is required.");
        var builder = new DbContextOptionsBuilder<SetupDbContext>();
        builder.UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", "setup"));
        return new SetupDbContext(builder.Options);
    }
}
