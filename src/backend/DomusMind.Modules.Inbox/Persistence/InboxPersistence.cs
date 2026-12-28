using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Inbox.Persistence;

internal static class InboxPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", InboxDbContext.Schema));

    public static DbContextOptions<InboxDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<InboxDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
