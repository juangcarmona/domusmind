using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Family.Persistence;

internal static class FamilyPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", FamilyDbContext.Schema));

    public static DbContextOptions<FamilyDbContext> Options(string connectionString)
    {
        var builder = new DbContextOptionsBuilder<FamilyDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
