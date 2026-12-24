using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Knowledge.Infrastructure;

/// <summary>Shared Npgsql options of the Knowledge DbContext: pgvector support, history table in the module schema.</summary>
internal static class KnowledgePersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.UseVector();
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", KnowledgeDbContext.Schema);
        });

    public static DbContextOptions<KnowledgeDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<KnowledgeDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
