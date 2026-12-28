using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DomusMind.Modules.Family.Persistence;

internal sealed class FamilyDbContextFactory : IDesignTimeDbContextFactory<FamilyDbContext>
{
    public FamilyDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__domusmind")
            ?? throw new InvalidOperationException("ConnectionStrings__domusmind is required.");
        var builder = new DbContextOptionsBuilder<FamilyDbContext>();
        FamilyPersistence.Configure(builder, connection);
        return new FamilyDbContext(builder.Options);
    }
}
