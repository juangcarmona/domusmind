using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks.Persistence;

internal static class TasksPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", TasksDbContext.Schema));
}
