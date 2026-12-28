using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Chats.Persistence;

internal static class ChatsPersistence
{
    public static void Configure(DbContextOptionsBuilder options, string? connectionString) =>
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", ChatsDbContext.Schema));

    public static DbContextOptions<ChatsDbContext> Options(string? connectionString)
    {
        var builder = new DbContextOptionsBuilder<ChatsDbContext>();
        Configure(builder, connectionString);
        return builder.Options;
    }
}
