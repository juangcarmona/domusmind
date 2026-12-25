using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Responsibilities.Persistence;

internal static class ResponsibilitiesPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", ResponsibilitiesDbContext.Schema));

    public static DbContextOptions<ResponsibilitiesDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<ResponsibilitiesDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
