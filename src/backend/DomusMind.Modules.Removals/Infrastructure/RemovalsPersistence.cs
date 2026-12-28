using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Removals.Infrastructure;

/// <summary>Shared Npgsql options of the Removals DbContext: the history table sits in the module schema.</summary>
internal static class RemovalsPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", RemovalsDbContext.Schema));

    public static DbContextOptions<RemovalsDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<RemovalsDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
