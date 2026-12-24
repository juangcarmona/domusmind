using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Persistence;

/// <summary>Shared Npgsql options of the Platform DbContext: the history table sits in the module schema.</summary>
internal static class PlatformPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema));

    public static DbContextOptions<PlatformDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<PlatformDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
