using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Languages.Persistence;

/// <summary>Shared Npgsql options of the Languages DbContext: the history table sits in the module schema.</summary>
internal static class LanguagesPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", LanguagesDbContext.Schema));

    public static DbContextOptions<LanguagesDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<LanguagesDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
