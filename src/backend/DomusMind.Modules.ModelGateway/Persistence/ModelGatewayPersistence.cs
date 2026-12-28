using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.ModelGateway.Persistence;

/// <summary>Shared Npgsql options of the Model gateway DbContext: the history table sits in the module schema.</summary>
internal static class ModelGatewayPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", ModelGatewayDbContext.Schema));

    public static DbContextOptions<ModelGatewayDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<ModelGatewayDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
