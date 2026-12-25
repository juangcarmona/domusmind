using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists.Persistence;

internal static class ListsPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", ListsDbContext.Schema));

    public static DbContextOptions<ListsDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<ListsDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
