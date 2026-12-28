using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation.Persistence;

/// <summary>Shared Npgsql options of the Operation DbContext: the history table sits in the module schema.</summary>
internal static class OperationPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", OperationDbContext.Schema));

    public static DbContextOptions<OperationDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<OperationDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
